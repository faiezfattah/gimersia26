using Alchemy.Inspector;
using UnityEngine;

public class SpriteAnimation : MonoBehaviour
{
    public SpriteRenderer SpriteRenderer;
    public Sprite[] Sprites;
    public float Delay = 1f;
    public bool PlayOnAwake = true;

    int _currentSpriteIndex;
    float _timer;

    void Awake()
    {
        if (PlayOnAwake) Play();
        else enabled = false;

        _currentSpriteIndex = Random.Range(0, Sprites.Length);
    }

    void Update()
    {
        if (!CanPlay())
        {
            enabled = false;
            return;
        }

        _timer += Time.deltaTime;

        if (_timer >= Delay)
        {
            while (_timer >= Delay)
            {
                _timer -= Delay;
                _currentSpriteIndex = (_currentSpriteIndex + 1) % Sprites.Length;
            }

            SpriteRenderer.sprite = Sprites[_currentSpriteIndex];
        }
    }

    [Button]
    public void Play()
    {
        if (!CanPlay())
        {
            enabled = false;
            return;
        }

        _currentSpriteIndex = 0;
        _timer = 0f;
        SpriteRenderer.sprite = Sprites[0];
        enabled = true;
    }

    [Button]
    public void Stop()
    {
        enabled = false;
    }

    bool CanPlay() => SpriteRenderer != null && Sprites != null && Sprites.Length > 0 && Delay > 0f;
}
