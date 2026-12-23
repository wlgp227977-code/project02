using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NotMyCompanion.EditorTools
{
    /// <summary>
    /// 캠프 배경에 2D 라이트를 쓰기 위한 준비. 2D 라이트는 2D 렌더러에서만 그려지므로
    /// URP 에셋에 2D 렌더러를 하나 더 넣고 캠프 카메라만 그것을 쓰게 한다. 다른 씬의 기본 렌더러는 그대로다.
    /// </summary>
    internal static class Camp2DLighting
    {
        private const string RendererPath = "Assets/Settings/Camp_Renderer2D.asset";
        private const string MaterialFolder = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";
        private static readonly string[] PipelinePaths = { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" };

        internal static void UseRenderer2D(Camera camera)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            // 카메라는 렌더러를 번호로 기억하므로 모든 URP 에셋에서 같은 번호여야 한다.
            var index = -1;
            foreach (var path in PipelinePaths)
            {
                var found = AddRenderer(path, renderer);
                if (index >= 0 && found != index)
                    throw new InvalidOperationException($"{path}의 2D 렌더러 번호({found})가 다른 URP 에셋({index})과 다릅니다.");
                index = found;
            }

            camera.GetUniversalAdditionalCameraData().SetRenderer(index);
        }

        private static int AddRenderer(string pipelinePath, ScriptableRendererData renderer)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath));
            var list = so.FindProperty("m_RendererDataList");
            for (var i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == renderer) return i;

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = renderer;
            so.ApplyModifiedPropertiesWithoutUndo();
            return list.arraySize - 1;
        }

        /// <summary>그림이 2D 라이트의 빛을 받을지(lit), 빛과 관계없이 제 색으로 보일지 정한다.</summary>
        internal static void SetLit(SpriteRenderer renderer, bool lit)
        {
            var path = MaterialFolder + (lit ? "Sprite-Lit-Default.mat" : "Sprite-Unlit-Default.mat");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) throw new InvalidOperationException($"재질이 없습니다: {path}");
            renderer.sharedMaterial = material;
        }

        /// <summary>화면 전체를 고르게 비추는 빛.</summary>
        internal static void Ambient(Transform parent, Color color, float intensity)
        {
            var light = NewLight("AmbientLight2D", parent, color, intensity);
            light.lightType = Light2D.LightType.Global;
        }

        /// <summary>한 점에서 퍼지는 빛. 반지름은 월드 단위다.</summary>
        internal static void Point(string name, Transform parent, Color color, float intensity, float radius)
        {
            var light = NewLight(name, parent, color, intensity);
            light.lightType = Light2D.LightType.Point;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = radius;
            light.falloffIntensity = 0.6f;
        }

        private static Light2D NewLight(string name, Transform parent, Color color, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.color = color;
            light.intensity = intensity;
            return light;
        }
    }
}
