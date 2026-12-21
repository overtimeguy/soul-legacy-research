using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Experimental.Rendering;

namespace UnitePost
{
    internal static class Targets
    {
        internal static RenderTextureDescriptor Color(RenderTextureDescriptor d, int w, int h, GraphicsFormat format)
        {
            d.width = Mathf.Max(w, 1);
            d.height = Mathf.Max(h, 1);
            d.msaaSamples = 1;
            d.bindMS = false;
            d.depthStencilFormat = GraphicsFormat.None;
            d.graphicsFormat = format;
            d.useMipMap = d.autoGenerateMips = d.enableRandomWrite = false;
            return d;
        }
        internal static TextureHandle New(RenderGraph g, RenderTextureDescriptor d, string name) =>
            UniversalRenderer.CreateRenderGraphTexture(g, d, name, false, FilterMode.Bilinear);
    }
}
