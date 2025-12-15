using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class BackgroundRenderer : MonoBehaviour {

    public ComputeShader raycastShader;
    private Dictionary<Vector2, MeshRenderer> meshRenderers = new Dictionary<Vector2, MeshRenderer>();
    private List<PixelLight> staticLights = new List<PixelLight>();
    private List<PixelLight> dynamicLights = new List<PixelLight>();
    private List<BoxCollider2D> colliders = new List<BoxCollider2D>();
    private int staticLightsLastCount = 0;
    private int dynamicLightsLastCount = 0;
    private int collidersLastCount = 0;
    private static readonly float pixelSize = 0.125f;
    private static readonly float pixelSizeHalf = pixelSize / 2f;
    private static readonly int textureWidth = 128;
    private static readonly int textureHeight = 72;
    private static readonly int threadGroupX = textureWidth / 8;
    private static readonly int threadGroupY = textureHeight / 8;
    private Dictionary<Vector2, Tuple<ComputeShader, ComputeShader>> shaderInstances = new Dictionary<Vector2, Tuple<ComputeShader, ComputeShader>>();
    private int kernel;
    static private ComputeBuffer staticLightsBuffer;
    static private ComputeBuffer dynamicLightsBuffer;
    static private ComputeBuffer linesBuffer;
    private Dictionary<Vector2, Tuple<RenderTexture, RenderTexture>> renderTextures = new Dictionary<Vector2, Tuple<RenderTexture, RenderTexture>>();
    private bool updateStatic = false;
    private bool updateDynamic = false;

    void Start()
    {
        kernel = raycastShader.FindKernel("CSMain");
    }

    public void Update() {
        if (updateDynamic) {
            UpdateDynamicLightsBuffer();
        }
        foreach (KeyValuePair<Vector2, Tuple<ComputeShader, ComputeShader>> shaderInstance in shaderInstances) {
            if (updateStatic) {
                shaderInstance.Value.Item1.Dispatch(kernel, threadGroupX, threadGroupY, 1);
            }
            if (updateDynamic) {
                shaderInstance.Value.Item2.Dispatch(kernel, threadGroupX, threadGroupY, 1);
            }
        }
        updateStatic = false;
    }

    public void RegisterMeshRenderer(Vector2 position, MeshRenderer renderer) {
        meshRenderers.Add(position, renderer);
        // Create shader instance
        ComputeShader staticShaderInstance = Instantiate(raycastShader);
        ComputeShader dynamicShaderInstance = Instantiate(raycastShader);
        shaderInstances.Add(position, new Tuple<ComputeShader, ComputeShader>(staticShaderInstance, dynamicShaderInstance));
        // Create RenderTexture
        RenderTexture staticLightMap = new RenderTexture(textureWidth, textureHeight, 16, RenderTextureFormat.ARGB32);
        staticLightMap.filterMode = FilterMode.Point;
        staticLightMap.enableRandomWrite = true;
        staticLightMap.Create();
        RenderTexture dynamicLightMap = new RenderTexture(textureWidth, textureHeight, 16, RenderTextureFormat.ARGB32);
        dynamicLightMap.filterMode = FilterMode.Point;
        dynamicLightMap.enableRandomWrite = true;
        dynamicLightMap.Create();
        renderTextures.Add(position, new Tuple<RenderTexture, RenderTexture>(staticLightMap, dynamicLightMap));
        // Assign RenderTexture to material
        renderer.material.SetTexture("_MainTex", staticLightMap);
        renderer.material.SetTexture("_DynamicLightMap", dynamicLightMap);
        // Set shader variables
        Vector2 textureOrigin = new Vector2((renderer.transform.position.x - (textureWidth / 16f)) + pixelSizeHalf,
            (renderer.transform.position.y - (textureHeight / 16f)) + pixelSizeHalf);
        staticShaderInstance.SetTexture(kernel, Shader.PropertyToID("Result"), staticLightMap);
        staticShaderInstance.SetFloats(Shader.PropertyToID("Origin"), new float[4] { textureOrigin.x, textureOrigin.y, 0, 0 });
        dynamicShaderInstance.SetTexture(kernel, Shader.PropertyToID("Result"), dynamicLightMap);
        dynamicShaderInstance.SetFloats(Shader.PropertyToID("Origin"), new float[4] { textureOrigin.x, textureOrigin.y, 0, 0 });
    }

    public void DeregisterMeshRenderer(Vector2 position) {
        meshRenderers.Remove(position);
        // Destroy shader instances
        Destroy(shaderInstances[position].Item1);
        Destroy(shaderInstances[position].Item2);
        shaderInstances.Remove(position);
        // Destroy render textures
        Destroy(renderTextures[position].Item1);
        Destroy(renderTextures[position].Item2);
        renderTextures.Remove(position);
    }

    public void AddCollider(BoxCollider2D collider) {
        colliders.Add(collider);
        UpdateLinesBuffer();
        if (staticLights.Count > 0) {
            updateStatic = true;
        }
    }

    public void RemoveCollider(BoxCollider2D collider) {
        colliders.Remove(collider);
        UpdateLinesBuffer();
        if (staticLights.Count > 0) {
            updateStatic = true;
        }
    }

    public void AddStaticLight(PixelLight light) {
        staticLights.Add(light);
        UpdateStaticLightsBuffer();
        updateStatic = true;
        foreach (KeyValuePair<Vector2, MeshRenderer> meshRenderer in meshRenderers) {
            meshRenderer.Value.material.SetFloat("_renderStatic", 1);
        }
    }

    public void RemoveStaticLight(PixelLight light) {
        staticLights.Remove(light);
        if (staticLights.Count == 0) {
            updateStatic = false;
            foreach (KeyValuePair<Vector2, MeshRenderer> meshRenderer in meshRenderers) {
                meshRenderer.Value.material.SetFloat("_renderStatic", 0);
            }
        } else {
            UpdateStaticLightsBuffer();
            updateStatic = true;
        }
    }

    public void AddDynamicLight(PixelLight light) {
        dynamicLights.Add(light);
        if (!updateDynamic) {
            updateDynamic = true;
            foreach (KeyValuePair<Vector2, MeshRenderer> meshRenderer in meshRenderers) {
                meshRenderer.Value.material.SetFloat("_renderDynamic", 1);
            }
        }
    }

    public void RemoveDynamicLight(PixelLight light) {
        dynamicLights.Remove(light);
        if (dynamicLights.Count == 0) {
            updateDynamic = false;
            foreach (KeyValuePair<Vector2, MeshRenderer> meshRenderer in meshRenderers) {
                meshRenderer.Value.material.SetFloat("_renderDynamic", 0);
            }
        }
    }

    private void UpdateLinesBuffer() {
        if (colliders.Count > 0) {
            Vector4[] vertices = new Vector4[colliders.Count * 2];
            for (int i = 0; i < colliders.Count; i++) {
                Vector2 extents = colliders[i].bounds.extents;
                Vector2 center = colliders[i].bounds.center;
                vertices[i * 2] = new Vector4(center.x - extents.x, center.y + extents.y, center.x + extents.x, center.y + extents.y);
                vertices[(i * 2) + 1] = new Vector4(center.x + extents.x, center.y - extents.y, center.x - extents.x, center.y - extents.y);
            }
            if (collidersLastCount != colliders.Count) {
                collidersLastCount = colliders.Count;
                if (linesBuffer != null) {
                    linesBuffer.Release();
                }
                linesBuffer = new ComputeBuffer(vertices.Length, 16, ComputeBufferType.Structured);
            }
            linesBuffer.SetData(vertices);
            foreach (KeyValuePair<Vector2, Tuple<ComputeShader, ComputeShader>> shaderInstance in shaderInstances) {
                shaderInstance.Value.Item1.SetBool(Shader.PropertyToID("CheckLines"), true);
                shaderInstance.Value.Item2.SetBool(Shader.PropertyToID("CheckLines"), true);
                shaderInstance.Value.Item1.SetBuffer(kernel, Shader.PropertyToID("Lines"), linesBuffer);
                shaderInstance.Value.Item2.SetBuffer(kernel, Shader.PropertyToID("Lines"), linesBuffer);
            }
            vertices = null;
        } else {
            foreach (KeyValuePair<Vector2, Tuple<ComputeShader, ComputeShader>> shaderInstance in shaderInstances) {
                shaderInstance.Value.Item1.SetBool(Shader.PropertyToID("CheckLines"), false);
                shaderInstance.Value.Item2.SetBool(Shader.PropertyToID("CheckLines"), false);
            }
        }
    }

    private void UpdateStaticLightsBuffer() {
        Vector4[] lightPositions = new Vector4[staticLights.Count * 3];
        for (int i = 0; i < staticLights.Count; i++) {
            lightPositions[(i * 3)] = new Vector4(staticLights[i].transform.position.x, staticLights[i].transform.position.y, staticLights[i].range, staticLights[i].falloff);
            lightPositions[(i * 3) + 1] = new Vector4(staticLights[i].tint.r * staticLights[i].tint.a, staticLights[i].tint.g * staticLights[i].tint.a, staticLights[i].tint.b * staticLights[i].tint.a, 0f);
            lightPositions[(i * 3) + 2] = new Vector4(Mathf.Cos(staticLights[i].transform.eulerAngles.z * Mathf.Deg2Rad), Mathf.Sin(staticLights[i].transform.eulerAngles.z * Mathf.Deg2Rad), staticLights[i].arc, 0f);
        }
        if (staticLightsLastCount != staticLights.Count) {
            staticLightsLastCount = staticLights.Count;
            if (staticLightsBuffer != null) {
                staticLightsBuffer.Release();
            }
            staticLightsBuffer = new ComputeBuffer(lightPositions.Length, 16, ComputeBufferType.Structured);
        }
        staticLightsBuffer.SetData(lightPositions);
        foreach (KeyValuePair<Vector2, Tuple<ComputeShader, ComputeShader>> shaderInstance in shaderInstances) {
            shaderInstance.Value.Item1.SetBuffer(kernel, Shader.PropertyToID("Lights"), staticLightsBuffer);
        }
        lightPositions = null;
    }

    private void UpdateDynamicLightsBuffer() {
        Vector4[] lightPositions = new Vector4[dynamicLights.Count * 3];
        for (int i = 0; i < dynamicLights.Count; i++) {
            lightPositions[(i * 3)] = new Vector4(dynamicLights[i].transform.position.x, dynamicLights[i].transform.position.y, dynamicLights[i].range, dynamicLights[i].falloff);
            lightPositions[(i * 3) + 1] = new Vector4(dynamicLights[i].tint.r * dynamicLights[i].tint.a, dynamicLights[i].tint.g * dynamicLights[i].tint.a, dynamicLights[i].tint.b * dynamicLights[i].tint.a, 0f);
            lightPositions[(i * 3) + 2] = new Vector4(Mathf.Cos(dynamicLights[i].transform.eulerAngles.z * Mathf.Deg2Rad), Mathf.Sin(dynamicLights[i].transform.eulerAngles.z * Mathf.Deg2Rad), dynamicLights[i].arc, 0f);
        }
        if (dynamicLightsLastCount != dynamicLights.Count) {
            dynamicLightsLastCount = dynamicLights.Count;
            if (dynamicLightsBuffer != null) {
                dynamicLightsBuffer.Release();
            }
            dynamicLightsBuffer = new ComputeBuffer(lightPositions.Length, 16, ComputeBufferType.Structured);
        }
        dynamicLightsBuffer.SetData(lightPositions);
        foreach (KeyValuePair<Vector2, Tuple<ComputeShader, ComputeShader>> shaderInstance in shaderInstances) {
            shaderInstance.Value.Item2.SetBuffer(kernel, Shader.PropertyToID("Lights"), dynamicLightsBuffer);
        }
        lightPositions = null;
    }

    private void OnDestroy() {
        if (dynamicLightsBuffer != null) {
            dynamicLightsBuffer.Dispose();
        }
        if (staticLightsBuffer != null) {
            staticLightsBuffer.Dispose();
        }
        if (linesBuffer != null) {
            linesBuffer.Dispose();
        }
    }
}
