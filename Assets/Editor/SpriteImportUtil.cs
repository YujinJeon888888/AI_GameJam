using UnityEditor;
using UnityEngine;

/// <summary>
/// UI에 쓸 PNG의 임포트 설정을 보정한다.
/// 핵심: SpriteMeshType.FullRect — 기본값 Tight는 투명 영역을 제외한 메시를 만들어
/// UI Image가 그 조각을 RectTransform 전체로 늘려 그리는 바람에 그림이 확대되어 보인다.
/// </summary>
public static class SpriteImportUtil
{
    public static bool EnsureUISprite(string path, int maxSize = 2048)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return false;

        // 주의: SetTextureSettings는 st 내용으로 전부 덮어쓴다.
        // importer 속성을 따로 만지고 나중에 SetTextureSettings를 부르면 그 변경이 되돌아간다 → st에만 쓴다.
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);

        bool dirty = st.textureType != TextureImporterType.Sprite
                     || st.spriteMode != (int)SpriteImportMode.Single
                     || st.spriteMeshType != SpriteMeshType.FullRect
                     || st.mipmapEnabled
                     || !st.alphaIsTransparency;

        st.textureType = TextureImporterType.Sprite;
        st.spriteMode = (int)SpriteImportMode.Single;   // Multiple이면 첫 조각만 로드돼 확대되어 보인다
        st.spriteMeshType = SpriteMeshType.FullRect;    // Tight면 투명 여백이 잘려 확대되어 보인다
        st.mipmapEnabled = false;
        st.alphaIsTransparency = true;
        imp.SetTextureSettings(st);

        if (imp.maxTextureSize < maxSize)
        {
            imp.maxTextureSize = maxSize;
            dirty = true;
        }

        if (dirty) imp.SaveAndReimport();
        return true;
    }
}
