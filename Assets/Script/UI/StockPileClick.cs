using UnityEngine;

namespace UI
{
    public class StockPileClick : MonoBehaviour
    {
        // Stock pile taps/clicks are handled through PointerInputHelper in CardDrag
        // so touch + mouse never double-fire or click through UI overlays.
    }
}
