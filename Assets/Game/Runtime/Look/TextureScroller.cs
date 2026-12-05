using UnityEngine;

namespace NycGame.Look
{
    /// <summary>Slides the base map of this renderer (fountain water) through a property block, so the shared
    /// material asset is never modified.</summary>
    [RequireComponent(typeof(Renderer))]
    public class TextureScroller : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.02f, 0.05f);
        public Vector2 tiling = Vector2.one;

        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        Renderer target;
        MaterialPropertyBlock block;

        void Awake()
        {
            target = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
        }

        void Update()
        {
            var offset = speed * Time.time;
            target.GetPropertyBlock(block);
            block.SetVector(BaseMapSt, new Vector4(tiling.x, tiling.y, Mathf.Repeat(offset.x, 1f), Mathf.Repeat(offset.y, 1f)));
            target.SetPropertyBlock(block);
        }
    }
}
