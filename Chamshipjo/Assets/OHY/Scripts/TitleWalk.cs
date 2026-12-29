using KTJ;
using UnityEngine;
using UnityEngine.UI;

namespace OHY.Scripts
{
    /// <summary>Start_OHY 전용. 비활성 Player의 걷기 프레임만 캔버스에 표시한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class TitleWalk : MonoBehaviour
    {
        [SerializeField] PlayerVisual source;
        Image body;

        void Awake()
        {
            body = GetComponent<Image>();
            if (!source || !source.Body)
            {
                Debug.LogError("Title walk needs a PlayerVisual with a body.", this);
                enabled = false;
            }
        }

        void Update()
        {
            // 원본의 방향 선택과 발걸음 간격을 그대로 사용하고 위치는 바꾸지 않는다.
            source.StepWalk(PlayerState.Move, new Vector2(-1f, -1f), Time.unscaledDeltaTime);
            if (body.sprite != source.Body.sprite)
                body.sprite = source.Body.sprite;
        }
    }
}
