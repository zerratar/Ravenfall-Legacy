using RavenNest.Models;
using Sirenix.OdinInspector;
using UnityEngine;

public class RedeemableDisplay : MonoBehaviour
{
    [SerializeField] private Transform display;
    [SerializeField] private Transform displayPosition;
    [SerializeField] private TMPro.TextMeshPro cost;

    public System.DateTime LastChanged;
    public RavenNest.Models.ItemType Type;

    public void ClearRedeemableItem()
    {
        if (displayPosition.childCount > 0)
        {
            var c = displayPosition.GetChild(0);
            GameObject.DestroyImmediate(c.gameObject);
        }

        cost.gameObject.SetActive(false);
        cost.text = "";
    }

    public void SetRedeemableItem(Item item, RavenNest.Models.RedeemableItem details, float maxRedeemableHeight = 2f)
    {
        if (displayPosition.childCount > 0)
        {
            var c = displayPosition.GetChild(0);
            GameObject.DestroyImmediate(c.gameObject);
            //DestroyImmediately(c.gameObject);
        }

        // an armor look is parts and a material, with no prefab of its own; an event item's model may not be in this
        // build yet: then a stand-in (the event pets) or the price alone, never an error
        var itemObj = string.IsNullOrEmpty(item.GenericPrefab) ? null : UnityEngine.Resources.Load<GameObject>(item.GenericPrefab);
        if (!itemObj && item.Category == ItemCategory.Pet) itemObj = PetModels.LoadStandIn(item.GenericPrefab);
        var obj = itemObj ? Instantiate(itemObj) : null;
        if (obj)
        {
            obj.transform.SetParent(displayPosition, false);
            obj.transform.localRotation = Quaternion.identity;
        }

        var renderer = obj ? obj.GetComponentInChildren<Renderer>() : null;
        if (renderer && renderer.bounds.size.y > maxRedeemableHeight)
        {
            // scale so we fit the max redeemable height
            var currentScale = obj.transform.localScale;
            var scale = maxRedeemableHeight / renderer.bounds.size.y;
            var newScale = new Vector3(scale * currentScale.x, scale * currentScale.y, scale * currentScale.z);
            obj.transform.localScale = newScale;
        }

        // a real font size and a gold price: a large base size shrunk with size tags left wide gaps between the lines
        cost.fontSize = 12f;
        cost.lineSpacing = -8f;
        cost.text = string.Format("{0}\n<size=82%><color=#FFD27A>{1} tokens", item.Name, details.Cost);
        cost.gameObject.SetActive(true);

        // make sure the position of this object is center of the cost
        var targetPosition = cost.bounds.center + cost.rectTransform.position;

        // we have to ensure all individual objects maintain their position so they dont fly around.
        var display_pos = display.position;
        var displayPosition_pos = displayPosition.position;
        var cost_pos = cost.rectTransform.position;

        // set the new position of this object to targetPosition
        this.transform.position = targetPosition;

        // reset the position of all the other objects
        display.position = display_pos;
        displayPosition.position = displayPosition_pos;
        cost.rectTransform.position = cost_pos;
    }

    [Button("Create Redeemable Spot")]
    private void CreateRedeemableSpot()
    {
        if (!cost)
        {
            cost = GetComponentInChildren<TMPro.TextMeshPro>(true);
        }

        if (!display)
        {
            display = this.transform.Find("Display");
        }

        if (displayPosition)
        {
            AdjustDisplayPosition();
            return;
        }

        var go = new GameObject("DisplayPosition");
        go.transform.SetParent(this.transform);
        displayPosition = go.transform;
        //go.transform.SetPositionAndRotation()
        AdjustDisplayPosition();
    }

    private void AdjustDisplayPosition()
    {
        var meshRenderer = display.GetComponent<MeshRenderer>();
        var bounds = meshRenderer.bounds;

        //bounds.max.y

        var pos = display.position;
        pos.y = bounds.max.y;
        pos.x = bounds.center.x;
        pos.z = bounds.center.z;
        //pos.y += (display.localScale.y * yOffset);
        displayPosition.SetPositionAndRotation(pos, display.rotation);
    }
}
