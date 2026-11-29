using TMPro;
using UnityEngine;

namespace Gimersia.Gameplay.Screen
{
    public class TextWaveAnimation : MonoBehaviour
    {
        public TextMeshProUGUI text;
        public float distance = 30f;
        public float duration = 1f;
        public float delay = 0.1f;

        private float _elapsed;

        private void OnEnable()
        {
            _elapsed = 0f;
        }

        private void OnDisable()
        {
            if (text != null && text.gameObject.activeInHierarchy)
            {
                text.ForceMeshUpdate();
            }
        }

        private void LateUpdate()
        {
            if (text == null || !text.isActiveAndEnabled || duration <= 0f)
            {
                return;
            }

            _elapsed += Time.unscaledDeltaTime;

            text.ForceMeshUpdate();
            TMP_TextInfo textInfo = text.textInfo;
            float speed = Mathf.PI / duration;

            for (int i = 0; i < textInfo.characterCount; i++)
            {
                TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
                if (!charInfo.isVisible)
                {
                    continue;
                }

                float offsetY = Mathf.Sin((_elapsed - i * delay) * speed) * distance;
                Vector3 offset = new Vector3(0f, offsetY, 0f);

                Vector3[] vertices = textInfo.meshInfo[charInfo.materialReferenceIndex].vertices;
                int vertexIndex = charInfo.vertexIndex;

                vertices[vertexIndex + 0] += offset;
                vertices[vertexIndex + 1] += offset;
                vertices[vertexIndex + 2] += offset;
                vertices[vertexIndex + 3] += offset;
            }

            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }
    }
}
