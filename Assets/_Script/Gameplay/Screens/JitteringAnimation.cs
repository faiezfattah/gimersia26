using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.UI;

public class JitteringAnimation : MonoBehaviour
{
    public Sprite[] Sprites;
    public Image Image;
    public float Duration = 1f;
    public bool PlayOnAwake = true;

    int _currentSpriteIndex;
    float _timer;

    void Awake()
    {
        if (PlayOnAwake) Play();
        else enabled = false;
    }

    void Update()
    {
        if (!CanPlay())
        {
            enabled = false;
            return;
        }

        var step = Duration / Sprites.Length;
        _timer += Time.unscaledDeltaTime;

        if (_timer >= step)
        {
            while (_timer >= step)
            {
                _timer -= step;
                _currentSpriteIndex = (_currentSpriteIndex + 1) % Sprites.Length;
            }

            Image.sprite = Sprites[_currentSpriteIndex];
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
        Image.sprite = Sprites[0];
        enabled = true;
    }

    [Button]
    public void Stop()
    {
        enabled = false;
    }

    bool CanPlay() => Image != null && Sprites != null && Sprites.Length > 0 && Duration > 0f;
}
