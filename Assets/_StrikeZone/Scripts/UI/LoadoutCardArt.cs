using System;
using UnityEngine;

namespace StrikeZone
{
    public sealed class LoadoutCardArt : ScriptableObject
    {
        public const string ResourcePath = "Loadouts/CardArt";

        [Serializable]
        public struct Image
        {
            public Texture2D texture;
            // Normalized coordinates with a bottom-left origin, as used by IMGUI.
            public Rect uv;

            public void Draw(Rect area)
            {
                if (texture == null || uv.width <= 0 || uv.height <= 0) return;
                float aspect = texture.width * uv.width / (texture.height * uv.height);
                float width = Mathf.Min(area.width, area.height * aspect);
                float height = width / aspect;
                var fitted = new Rect(area.center.x - width / 2, area.center.y - height / 2, width, height);
                var previousColor = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTextureWithTexCoords(fitted, texture, uv, true);
                GUI.color = previousColor;
            }
        }

        public Image[] images;
    }
}
