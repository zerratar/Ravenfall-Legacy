using System.IO.Pipes;
using System.Text;
using System;
using System.Linq;
using System.Threading;
using System.Net;
using Newtonsoft.Json;
using System.IO;
using System.Threading.Tasks;

namespace RavenfallDataPipe
{

    public class QueryEngineWebAPIServer : IDisposable
    {
        private readonly HttpListener listener;
        private readonly QueryEngine engine;
        private readonly Func<bool> alwaysReturnArray;
        private readonly SynchronizationContext mainThread;
        private bool disposed;

        /// <summary>How long a query may wait for the game's main thread before it gives up.</summary>
        private static readonly TimeSpan MainThreadTimeout = TimeSpan.FromSeconds(5);

        /// <param name="alwaysReturnArray">
        /// Supplied by the game so this assembly does not depend on PlayerSettings. Invoked per
        /// request rather than cached, so changing the setting still takes effect immediately.
        /// Defaults to false when not provided.
        /// </param>
        /// <param name="mainThread">
        /// The game's main thread. Queries run there: the tables read game objects and timers that may only be
        /// read on the main thread, and lists the game changes while it runs. Null runs them on the listener's thread.
        /// </param>
        public QueryEngineWebAPIServer(QueryEngineContext context, Func<bool> alwaysReturnArray = null, SynchronizationContext mainThread = null)
        {
            this.listener = new HttpListener();
            this.engine = new QueryEngine(context);
            this.alwaysReturnArray = alwaysReturnArray ?? (() => false);
            this.mainThread = mainThread;
        }

        private async Task<System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>> RunAsync(string query)
        {
            if (mainThread == null || SynchronizationContext.Current == mainThread)
                return await engine.ProcessAsync(query);

            var done = new TaskCompletionSource<System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, object>>>(TaskCreationOptions.RunContinuationsAsynchronously);
            mainThread.Post(async _ =>
            {
                try { done.TrySetResult(await engine.ProcessAsync(query)); }
                catch (Exception exc) { done.TrySetException(exc); }
            }, null);

            if (await Task.WhenAny(done.Task, Task.Delay(MainThreadTimeout)) != done.Task)
                throw new TimeoutException("The game did not answer the query in time.");
            return await done.Task;
        }

        public void Start(string prefix)//string host, string apiRoute, int apiPort)
        {
            //var prefix = $"http://{host ?? "*"}:{apiPort}/" + (!string.IsNullOrEmpty(apiRoute) ? apiRoute + "/" : "");
            if (!prefix.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                prefix = "http://" + prefix;
            if (!prefix.EndsWith("/")) prefix = prefix + "/";
            try
            {
                this.listener.Prefixes.Add(prefix);
                this.listener.Start();
                Shinobytes.Debug.Log("Query Engine Web API Server Started on: " + prefix);
                this.listener.BeginGetContext(OnContextReceived, this.listener);
            }
            catch (Exception exc)
            {
                Shinobytes.Debug.LogError("Failed to start Query Engine Web API Server (" + prefix + "): " + exc.ToString());
            }
        }
        private async void OnContextReceived(IAsyncResult ar)
        {
            if (disposed)
            {
                return;
            }

            try
            {
                var context = this.listener.EndGetContext(ar);
                if (context != null)
                {
                    await HandleRequest(context);
                }
            }
            catch (Exception exc)
            {
                Shinobytes.Debug.LogError("OnContextReceived: " + exc.ToString());
            }

            try
            {
                if (this.listener.IsListening)
                {
                    this.listener.BeginGetContext(OnContextReceived, this.listener);
                }
            }
            catch { }
        }

        private async Task HandleRequest(HttpListenerContext context)
        {
            try
            {
                using (context.Response)
                {
                    context.Response.StatusCode = 200;
                    context.Response.ContentType = "application/json";

                    if (TryGetContent(context, out var query))
                    {
                        //Shinobytes.Debug.Log("Query Engine - Processing Query: " + query);
                        try
                        {
                            var result = await RunAsync(query);

                            if (!alwaysReturnArray())
                            {
                                if (result.Count == 0)
                                {
                                    WriteJsonResponse("{}", context);
                                    return;
                                }

                                if (result.Count == 1)
                                {
                                    WriteResponse(result[0], context);
                                    return;
                                }
                            }

                            WriteResponse(result, context);
                        }
                        catch (Exception exc)
                        {
                            WriteResponse("Failed to parse the following query: '" + query + "', exception: " + exc, context);
                        }
                    }
                    else
                    {
                        //Shinobytes.Debug.Log("Query Engine - Bad Request: " + context.Request.Url.LocalPath);
                        WriteResponse("Empty queries, bad queries!", context);
                    }

                    //var target = context.Request.Url.LocalPath.Split('/').LastOrDefault();
                    //if (!string.IsNullOrEmpty(target) && target.IndexOf('.') > 0)
                    //{
                    //    var method = target.Split('.')[0];
                    //    switch (method.ToLower())
                    //    {
                    //        case "query":
                    //            if (TryGetContent(context, out var query))
                    //            {
                    //                WriteResponse(await engine.ProcessAsync(query), context);
                    //            }
                    //            else
                    //            {
                    //                WriteResponse("Empty queries, bad queries!", context);
                    //            }
                    //            break;
                    //        default:
                    //            Shinobytes.Debug.Log("Query Engine Request, unhandled method: " + method);
                    //            break;
                    //    }
                    //}

                    context.Response.Close();
                }

            }
            catch (Exception exc)
            {
                Shinobytes.Debug.LogError("Query Engine - Bad Request: " + context.Request.Url.LocalPath + ", Error: " + exc);
            }
        }


        private bool TryGetContent(HttpListenerContext context, out string content)
        {
            content = null;

            if (context.Request.HttpMethod == "GET")
            {
                content = context.Request.Url.ToString().Split('/').LastOrDefault();
                return true;
            }

            if (context.Request.ContentLength64 > 0)
            {
                try
                {
                    using (var sr = new StreamReader(context.Request.InputStream))
                    {
                        content = sr.ReadToEnd();
                        return !string.IsNullOrEmpty(content);
                    }
                }
                catch (Exception exc)
                {

                    Shinobytes.Debug.LogError("QueryEngineWebApiServer.TryGetContent: " + exc);
                }
            }
            return false;
        }

        private bool TryGetBody<T>(HttpListenerContext context, out T value, out string json)
        {
            value = default;
            if (TryGetContent(context, out json))
            {
                try
                {
                    value = JsonConvert.DeserializeObject<T>(json);
                    return true;
                }
                catch (Exception exc)
                {
                    Shinobytes.Debug.LogError("QueryEngineWebApiServer.TryGetBody: " + exc);
                }
            }
            return false;
        }

        private void WriteJsonResponse(string json, HttpListenerContext context, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            var bytes = UTF8Encoding.UTF8.GetBytes(json);
            context.Response.ContentLength64 = bytes.Length;
            context.Response.StatusCode = (int)statusCode;
            using (var bw = new BinaryWriter(context.Response.OutputStream))
            {
                bw.Write(bytes);
            }
        }

        private void WriteResponse<T>(T data, HttpListenerContext context, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            var json = JsonConvert.SerializeObject(data);
            WriteJsonResponse(json, context, statusCode);
        }


        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (listener == null) return;
            try { this.listener.Stop(); } catch { }
        }
    }


    public class TableNotFoundException : Exception
    {
        public TableNotFoundException() { }
        public TableNotFoundException(string message) : base(message)
        {
        }
    }
}