using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace UnitePost
{
    [System.Serializable, VolumeComponentMenu("Unite Post/Bloom"), SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class UniteBloom : VolumeComponent, IPostProcessComponent
    {
        public ClampedFloatParameter intensity = new(0, 0, 6);
        public ClampedFloatParameter threshold = new(1, 0, 4);
        public BoolParameter highQuality = new(false);
        public bool IsActive() => intensity.value > 0;
    }
}
