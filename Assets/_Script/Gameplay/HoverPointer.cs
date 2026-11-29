using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

[SelectionBase]
public class HoverPointer : MonoBehaviour
{
    public SpriteRenderer SpriteRenderer;
    public float BeginY = 0.2f;
    public float EndY = 0.3f;
    public float Duration = 0.5f;
    MotionHandle _handle;
    MotionHandle _moveHandle;
    void Awake()
    {
        _handle = LMotion
            .Create(BeginY, EndY, Duration)
            .WithLoops(-1, LoopType.Yoyo)
            .BindToLocalPositionY(SpriteRenderer.transform);
    }
    void OnDestroy()
    {
        _handle.TryComplete();
        _moveHandle.TryComplete();
    }
    public void MoveTo(Vector3 position, float duration = 0.3f)
    {
        Show();
        // _moveHandle.TryComplete();
        
        _moveHandle = LMotion
            .Create(transform.position, position, duration)
            .WithEase(Ease.OutQuad)
            .WithOnComplete(() => _moveHandle = MotionHandle.None)
            .BindToPosition(transform);
    }
    public void Show()
    {
        SpriteRenderer.enabled = true;
    }

    public void Hide()
    {
        SpriteRenderer.enabled = false;
    }
}