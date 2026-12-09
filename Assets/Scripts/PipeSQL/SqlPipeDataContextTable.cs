using System;
using System.Collections.Generic;
using System.Linq;

namespace RavenfallDataPipe
{
    public abstract class SqlPipeDataContextTable
    {
        public IReadOnlyList<string> ColumnNames { get; set; }
        public string Name { get; set; }
        public bool IsSingleRow { get; private set; }
        public abstract void LoadRows();
        public abstract int GetRowCount();
        public abstract SqlPipeDataContextRowColumn GetColumn(string name);
        public abstract SqlPipeDataContextRow GetRow(int index);

        public void HasOnlyOneRow()
        {
            IsSingleRow = true;
        }
    }


    public class SqlPipeDataContextTable<T> : SqlPipeDataContextTable
    {
        public Func<IEnumerable<T>> DataSource { get; set; }
        public SqlPipeDataContextRowColumn<T>[] Columns { get; set; }
        // The rows of the last LoadRows, built fresh from the data source each time. An older cache kept rows between
        // queries: tables without a primary key (meters) gained a full new set on every row read and froze the game
        // in tower fights (abrokecube on Discord, 2026-12-06), and a table whose source went empty (the stream quest
        // once it ended) kept showing its last row.
        private List<SqlPipeDataContextRow<T>> rows = new List<SqlPipeDataContextRow<T>>();
        private SqlPipeDataContextRowColumn<T> primaryKeyColumn;

        public SqlPipeDataContextTable(string name, Func<IEnumerable<T>> dataSource, params SqlPipeDataContextRowColumn<T>[] columns)
        {
            Name = name;
            DataSource = dataSource;
            Columns = columns;
            ColumnNames = columns.Select(x => x.Name).ToList();
            primaryKeyColumn = this.Columns.FirstOrDefault(x => x.IsPrimaryKey);
        }

        /// <summary>
        /// The rows as the data source has them now (reads the source again).
        /// </summary>
        public IReadOnlyList<SqlPipeDataContextRow<T>> Rows
        {
            get
            {
                LoadRows();
                return rows;
            }
        }

        public override void LoadRows()
        {
            var fresh = new List<SqlPipeDataContextRow<T>>();
            var source = DataSource();
            if (source != null)
            {
                // a primary key still means one row per key (the last one wins)
                var byKey = primaryKeyColumn != null && !IsSingleRow ? new Dictionary<string, int>() : null;
                foreach (var s in source)
                {
                    if (s == null) continue;
                    var row = new SqlPipeDataContextRow<T>(s, Columns);
                    if (IsSingleRow)
                    {
                        fresh.Clear();
                        fresh.Add(row);
                        continue;
                    }

                    if (byKey != null)
                    {
                        var key = row.GetPrimaryKey() ?? "";
                        if (byKey.TryGetValue(key, out var at))
                        {
                            fresh[at] = row;
                            continue;
                        }
                        byKey[key] = fresh.Count;
                    }

                    fresh.Add(row);
                }
            }

            rows = fresh;
        }

        public override SqlPipeDataContextRowColumn GetColumn(string name)
        {
            return Columns.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public override int GetRowCount()
        {
            return this.rows?.Count ?? 0;
        }

        // the row from the last LoadRows; reading the source again here gave each row read its own rebuild
        public override SqlPipeDataContextRow GetRow(int index)
        {
            return rows[index];
        }
    }
}