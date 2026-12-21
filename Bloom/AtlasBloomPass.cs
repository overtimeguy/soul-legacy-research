using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Experimental.Rendering;

namespace UnitePost
{
    // Four horizontal draws share one atlas attachment, as do the four vertical draws.
    internal sealed class AtlasBloomPass : ScriptableRenderPass
    {
        readonly Material material;
        readonly Vector2Int[] levels = new Vector2Int[5];
        readonly Rect[] viewports = new Rect[4];
        readonly TextureHandle[] sources = new TextureHandle[4];
        readonly Vector4[] tiles = new Vector4[4], clamp = new Vector4[4], kernel = new Vector4[128];
        static readonly int[] Mobile = {4,4,6,14}, High = {8,12,16,32};
        static readonly int Level = Shader.PropertyToID("_MipmapCount");
        static readonly int Result = Shader.PropertyToID("_UniteBloom");
        static readonly int Input = Shader.PropertyToID("_BlitTexture");
        static readonly int Down = Shader.PropertyToID("_DownSampleTexture");
        static readonly int Delta = Shader.PropertyToID("_DownSampleTexture_TexelSize");
        RTHandle result;
        Vector2Int atlas, cached;
        bool hq;

        public AtlasBloomPass(Material mat)
        {
            material = mat;
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        }
        public void Release() { result?.Release(); result = null; }

        void Layout(int width, int height, bool high)
        {
            if (cached.x == width && cached.y == height && hq == high) return;
            cached = new(width,height);
            hq = high;
            CoreUtils.SetKeyword(material,"CUSTOM_BLOOM_SAMPLEQUALITY_HIGH", high);
            var counts = high ? High : Mobile;
            int w = Mathf.Max(1,width/2), h = Mathf.Max(1,height/2);
            int x = 0, y = 0;
            atlas = default;
            for (int i = 0; i < levels.Length; i++)
            {
                float factor = i == 1 ? .92f : i == 3 ? .46f : .5f;
                w = Mathf.Max(1, Mathf.CeilToInt(w*factor));
                h = Mathf.Max(1, Mathf.CeilToInt(h*factor));
                levels[i] = new(w,h);
                if (i == 0) continue;
                viewports[i-1] = new(x,y,w,h);
                atlas = Vector2Int.Max(atlas, new(x+w,y+h));
                if (i%2 == 1) x += w+1; else y += h+1;
            }
            for (int i = 0; i < 4; i++)
            {
                Rect r = viewports[i];
                float top = r.y;
                tiles[i] = new(r.width/atlas.x, r.height/atlas.y, r.x/atlas.x, top/atlas.y);
                clamp[i] = new((r.x+.5f)/atlas.x,(top+.5f)/atlas.y,(r.xMax-.5f)/atlas.x,(top+r.height-.5f)/atlas.y);
                int n = counts[i], start = i*(high ? 32 : 16);
                float sigma = .1767f*n+.7067f, sum = 0;
                for (int j = 0; j < n; j++)
                {
                    float t = j-(n-1)*.5f;
                    float weight = Mathf.Exp(-t*t/(2*sigma*sigma));
                    sum += weight;
                    kernel[start+j] = new(t/r.width, t/atlas.y, weight, 0);
                }
                for (int j = 0; j < n; j++) kernel[start+j].z /= sum;
            }
            material.SetVector("_BloomMipmapSampleCount",new(counts[0],counts[1],counts[2],counts[3]));
            material.SetVectorArray("_BloomMipmapTilingOffset",tiles);
            material.SetVectorArray("_BloomMipmapUVClamp",clamp);
            material.SetVectorArray("_BloomMipmapBlurData",kernel);
        }

        sealed class Draw
        {
            public Material mat;
            public TextureHandle src;
            public int pass;
            public Vector4 texel;
            public Rect[] rects;
            public readonly TextureHandle[] mips = new TextureHandle[4];
        }

        void Raster(RenderGraph g, string name, int pass, TextureHandle src, TextureHandle dst, int w=1, int h=1)
        {
            using var b = g.AddRasterRenderPass<Draw>(name, out var d);
            d.mat = material;
            d.pass = pass;
            d.src = src;
            d.texel = new(1f/w,1f/h,w,h);
            d.rects = viewports;
            if (pass == 3)
            {
                for (int i = 0; i < 4; i++)
                    b.UseTexture(d.mips[i] = sources[i]);
            }
            else b.UseTexture(src);
            b.SetRenderAttachment(dst, 0, AccessFlags.WriteAll);
            b.AllowGlobalStateModification(true);
            if (pass == 1) b.SetGlobalTextureAfterPass(dst, Result);
            b.SetRenderFunc(static (Draw data, RasterGraphContext ctx) =>
            {
                var cmd = ctx.cmd;
                if (data.pass == 2)
                {
                    cmd.SetGlobalTexture(Down,data.src);
                    cmd.SetGlobalVector(Delta,data.texel);
                }
                else if (data.pass != 3) cmd.SetGlobalTexture(Input,data.src);
                if (data.pass == 1) cmd.SetGlobalFloat("_UniteBloomEnabled",1);
                int count = data.pass >= 3 ? 4 : 1;
                for (int i = 0; i < count; i++)
                {
                    if (count == 4)
                    {
                        cmd.SetViewport(data.rects[i]);
                        cmd.SetGlobalInteger(Level,i);
                        if (data.pass == 3) cmd.SetGlobalTexture(Input,data.mips[i]);
                    }
                    cmd.DrawProcedural(Matrix4x4.identity,data.mat,data.pass,MeshTopology.Triangles,3);
                }
            });
        }

        public override void RecordRenderGraph(RenderGraph g, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;
            var desc = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
            var v = VolumeManager.instance.stack.GetComponent<UniteBloom>();
            Layout(desc.width,desc.height,v.highQuality.value);
            material.SetFloat("_BloomThreshold",Mathf.GammaToLinearSpace(v.threshold.value));
            material.SetFloat("_BloomIntensity",Mathf.Sqrt(v.intensity.value));
            var format = GraphicsFormat.B10G11R11_UFloatPack32;
            if (!SystemInfo.IsFormatSupported(format,GraphicsFormatUsage.Render)) format = GraphicsFormat.R8G8B8A8_UNorm;
            var half = Targets.Color(desc,desc.width/2,desc.height/2,format);
            var prev = Targets.New(g, half, "Unite Bloom / Bright");
            Raster(g,"Unite Bloom / Prefilter",0,resources.activeColorTexture,prev);
            int w = half.width, h = half.height;
            for (int i = 0; i < levels.Length; i++)
            {
                var size = levels[i];
                var mip = Targets.New(g, Targets.Color(desc,size.x,size.y,format),"Unite Bloom / Mip");
                Raster(g,"Unite Bloom / Downsample",2,prev,mip,w,h);
                if (i > 0) sources[i-1] = mip;
                prev = mip;
                w = size.x;
                h = size.y;
            }
            var packed = Targets.Color(desc,atlas.x,atlas.y,format);
            var horizontal = Targets.New(g,packed,"Unite Bloom / Atlas H");
            var vertical = Targets.New(g,packed,"Unite Bloom / Atlas V");
            Raster(g,"Unite Bloom / Horizontal",3,default,horizontal);
            Raster(g,"Unite Bloom / Vertical",4,horizontal,vertical);
            // UberPost reads a global outside our render graph passes. Keep its target alive.
            var outDesc = Targets.Color(desc,levels[1].x,levels[1].y,format);
            RenderingUtils.ReAllocateHandleIfNeeded(ref result,outDesc,FilterMode.Bilinear,TextureWrapMode.Clamp,name:"Unite Bloom / Combined");
            Raster(g,"Unite Bloom / Combine",1,vertical,g.ImportTexture(result));
        }
    }
}
