using UnityEngine;

namespace Game.Client.Character
{
    // The 단련 tab's content is laid out top-down on a 1080-wide design (canvas units, the canvas
    // scales with the screen's width). On a screen shorter than that design for its width (a 3:4
    // tablet, the editor's Simulator view) the lower part — the training buttons — used to sit
    // under the bottom tab bar, which took the taps (a tap on 외공 단련 opened the 무공 tab).
    // The content now shrinks as a whole until it fits the page between the bars.
    public static class CharacterInfoLayout
    {
        // Lowest point of the content below the page's top: the status line under the buttons
        // (centre -1320, 60 high) and a margin.
        public const float DesignHeight = 1370f;
        // The training buttons: centre 1210 below the top, 140 high.
        public const float ButtonCentreY = -1210f;
        public const float ButtonHeight = 140f;

        // Uniform scale for the content in a page `pageHeight` canvas units tall (never enlarges).
        public static float Scale(float pageHeight)
        {
            if (pageHeight <= 0f)
                return 1f;
            return Mathf.Min(1f, pageHeight / DesignHeight);
        }

        // How far the bottom of the training buttons is above the page's bottom edge, once scaled
        // (canvas units; negative = under whatever lies below the page, i.e. the tab bar).
        public static float ButtonClearance(float pageHeight)
        {
            float s = Scale(pageHeight);
            float buttonBottomFromTop = (-ButtonCentreY + ButtonHeight * 0.5f) * s;
            return pageHeight - buttonBottomFromTop;
        }
    }
}
