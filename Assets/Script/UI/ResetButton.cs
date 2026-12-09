using UnityEngine;
using UnityEngine.UI;
using Managers;

namespace UI
{
    [RequireComponent(typeof(Button))]
    public class ResetButton : MonoBehaviour
    {
        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            if (button.onClick.GetPersistentEventCount() == 0)
            {
                button.onClick.AddListener(OnResetClicked);
            }
        }

        public void OnResetClicked()
        {
            DeckManager.instance?.ResetGame();
        }
    }
}
