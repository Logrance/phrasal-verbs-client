using UnityEngine;

namespace Dunes.Game
{
    /// <summary>The final colour grade: exposure, cool shadows, warm lamps, vignette and grain.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class NightGrade : MonoBehaviour
    {
        public Shader shader;
        public float exposure = 1.6f;

        Material material;

        void OnDisable()
        {
            if (material != null) DestroyImmediate(material);
        }

        void OnRenderImage(RenderTexture source, RenderTexture target)
        {
            if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetFloat("_Exposure", exposure);
            Graphics.Blit(source, target, material, 2);
        }
    }
}
