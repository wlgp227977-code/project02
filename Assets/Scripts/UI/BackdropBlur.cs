using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NotMyCompanion.UI
{
    /// <summary>카메라에 보이는 화면을 한 번 찍어 흐린 그림으로 만든다. 멈춘 그림이라 매 프레임 흐리게 하는 비용이 들지 않는다.</summary>
    public static class BackdropBlur
    {
        private const int Height = 256;
        private const int Steps = 3; // 절반으로 줄이기를 되풀이하는 수. 클수록 더 흐리다.

        /// <summary>흐린 그림을 돌려준다. 다 쓰면 지워야 한다. 그릴 수 없는 환경이면 null.</summary>
        /// <param name="aspect">화면의 폭 ÷ 높이.</param>
        public static Texture2D Capture(Camera camera, float aspect)
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest();
            if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;

            var width = Mathf.Max(1, Mathf.RoundToInt(Height * aspect));
            var current = RenderTexture.GetTemporary(width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            request.destination = current;
            RenderPipeline.SubmitRenderRequest(camera, request);

            // 작게 줄였다가 다시 키우면 옆 픽셀끼리 섞여 흐려진다.
            for (var i = 1; i <= Steps; i++) current = Resize(current, width >> i, Height >> i);
            for (var i = Steps - 1; i >= 0; i--) current = Resize(current, width >> i, Height >> i);

            var active = RenderTexture.active;
            RenderTexture.active = current;
            var result = new Texture2D(width, Height, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            result.ReadPixels(new Rect(0f, 0f, width, Height), 0, 0);
            result.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(current);
            return result;
        }

        private static RenderTexture Resize(RenderTexture source, int width, int height)
        {
            var result = RenderTexture.GetTemporary(Mathf.Max(1, width), Mathf.Max(1, height), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            source.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, result);
            RenderTexture.ReleaseTemporary(source);
            return result;
        }
    }
}
