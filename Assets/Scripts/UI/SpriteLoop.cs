using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>그림 한 장을 장면으로 바꿔 가며 끝없이 되풀이한다. 색과 투명도는 건드리지 않는다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteLoop : MonoBehaviour
    {
        [Tooltip("순서대로 보여 줄 장면. 모두 크기가 같아야 한다")]
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField] private float framesPerSecond = 8f;

        private SpriteRenderer _renderer;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames.Length == 0) return;
            _renderer.sprite = frames[(int)Mathf.Repeat(Time.time * framesPerSecond, frames.Length)];
        }
    }
}
