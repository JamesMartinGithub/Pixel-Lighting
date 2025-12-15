using UnityEngine;

[RequireComponent(typeof(BackgroundRenderer))]
public class BackgroundRendererTester : MonoBehaviour {

    public PixelLight pixelLight;
    public BoxCollider2D boxCollider;
    public bool addStaticLight;
    public bool removeStaticLight;
    public bool addDynamicLight;
    public bool removeDynamicLight;
    public bool addCollider;
    public bool removeCollider;
    private BackgroundRenderer bgRend;

    private void Start() {
        bgRend = GetComponent<BackgroundRenderer>();
    }

    void Update() {
        if (addStaticLight && pixelLight != null) {
            addStaticLight = false;
            bgRend.AddStaticLight(pixelLight);
        }
        if (removeStaticLight && pixelLight != null) {
            removeStaticLight = false;
            bgRend.RemoveStaticLight(pixelLight);
        }
        if (addDynamicLight && pixelLight != null) {
            addDynamicLight = false;
            bgRend.AddDynamicLight(pixelLight);
        }
        if (removeDynamicLight && pixelLight != null) {
            removeDynamicLight = false;
            bgRend.RemoveDynamicLight(pixelLight);
        }
        if (addCollider && boxCollider != null) {
            addCollider = false;
            bgRend.AddCollider(boxCollider);
        }
        if (removeCollider && boxCollider != null) {
            removeCollider = false;
            bgRend.RemoveCollider(boxCollider);
        }
    }
}