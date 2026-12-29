using UnityEngine;
using UnityEngine.UI;

/// <summary>화면 전체에 옅은 막을 덮어 밝기를 바꾼다.</summary>
public static class SettingsUIBrightness
{
    // 이 밝기에서는 화면에 아무것도 덮지 않는다. 낮추면 검은색, 높이면 옅은 흰색을 덮는다.
    const int Neutral = 7;
    const float DarkenStep = 0.09f;
    const float BrightenStep = 0.04f;
    const int TopSortingOrder = 32767;

    static Image cover;

    public static void Apply(int brightness)
    {
        int difference = brightness - Neutral;
        if (cover == null)
        {
            if (difference == 0) return;
            cover = CreateCover();
        }
        cover.color = difference < 0
            ? new Color(0f, 0f, 0f, -difference * DarkenStep)
            : new Color(1f, 1f, 1f, difference * BrightenStep);
    }

    // 씬이 바뀌어도 남아서 모든 화면 위에 덮인다. 클릭은 막지 않는다.
    static Image CreateCover()
    {
        GameObject owner = new GameObject("Brightness Cover", typeof(Canvas), typeof(Image));
        Object.DontDestroyOnLoad(owner);
        Canvas canvas = owner.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = TopSortingOrder;
        Image image = owner.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }
}
