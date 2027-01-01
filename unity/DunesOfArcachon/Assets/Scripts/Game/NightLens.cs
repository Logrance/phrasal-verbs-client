using UnityEngine;

namespace Dunes.Game
{
    /// <summary>
    /// Focus and blur. Walking is mostly sharp; in a conversation the lens zooms in on the person
    /// and everything behind them falls out of focus.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class NightLens : MonoBehaviour
    {
        public Shader shader;
        public float walkingFocus = 18f, walkingBlur = 0.006f, walkingView = 62f;
        public float talkingBlur = 0.03f, talkingView = 34f;

        /// <summary>The person in focus, or null while walking.</summary>
        [System.NonSerialized] public Transform subject;
        [System.NonSerialized] public float focus, blur, near;

        Camera view;
        Material material;

        void OnEnable()
        {
            view = GetComponent<Camera>();
            view.depthTextureMode |= DepthTextureMode.Depth;
            focus = walkingFocus;
            blur = walkingBlur;
        }

        void OnDisable()
        {
            if (material != null) DestroyImmediate(material);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            bool talking = subject != null;
            float ease = 1f - Mathf.Exp(-3.5f * Time.deltaTime);
            focus = Mathf.Lerp(focus, talking ? Vector3.Distance(transform.position, subject.position) : walkingFocus, ease);
            blur = Mathf.Lerp(blur, talking ? talkingBlur : walkingBlur, ease);
            near = Mathf.Lerp(near, talking ? 1f : 0f, ease);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, talking ? talkingView : walkingView, ease);
        }

        void OnPreCull()
        {
            Shader.SetGlobalFloat("_LensFocus", focus);
            Shader.SetGlobalFloat("_LensBlur", blur);
            Shader.SetGlobalFloat("_LensNear", near);
        }

        // Before transparent things are drawn, so that the lamps are not blurred twice.
        [ImageEffectOpaque]
        void OnRenderImage(RenderTexture source, RenderTexture target)
        {
            if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            var half = RenderTexture.GetTemporary(source.width / 2, source.height / 2, 0, source.format);
            half.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, half, material, 0);
            material.SetTexture("_BlurTex", half);
            Graphics.Blit(source, target, material, 1);
            RenderTexture.ReleaseTemporary(half);
        }
    }
}
