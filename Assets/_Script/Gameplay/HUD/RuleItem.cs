using TMPro;
using UnityEngine;

public class RuleItem : MonoBehaviour {
    static Color Transparent50 = new Color(1,1,1, 0.5f);
    public TextMeshProUGUI Text;
    public void SetText(string text)
    {
        Text.text = text;
    }
    public void SetNormal() 
    {
        Text.fontStyle = FontStyles.Normal;
        Text.color = Color.white;
    }
    public void SetCrossedOut() 
    {
        Text.fontStyle = FontStyles.Strikethrough | FontStyles.Italic;
        Text.color = Transparent50;
    }
}