using System.Threading;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace AsyncToolkit.Examples
{
    public class ExampleWindowView : MonoBehaviour
    {
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _countdownText;
        [SerializeField] private RectTransform _content;

        public void Show()
        {
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SetOnCloseButtonClicked(Action onCloseButtonClicked)
        {
            _closeButton.onClick.RemoveAllListeners();
            _closeButton.onClick.AddListener(() => onCloseButtonClicked());
        }

        public void SetCountdownText(int secondsLeft)
        {
            _countdownText.text = secondsLeft.ToString();
        }

        public async Awaitable PulseAsync(CancellationToken cancellationToken)
        {
            const float pulseDurationInSeconds = 0.25f;
            var passedTimeInSeconds = 0f;

            while (passedTimeInSeconds < pulseDurationInSeconds)
            {
                passedTimeInSeconds += Time.deltaTime;
                var scale = 1f + Mathf.Sin(passedTimeInSeconds / pulseDurationInSeconds * Mathf.PI) * 0.1f;
                _content.localScale = Vector3.one * scale;
                await Awaitable.NextFrameAsync(cancellationToken);
            }

            _content.localScale = Vector3.one;
        }
    }
}
