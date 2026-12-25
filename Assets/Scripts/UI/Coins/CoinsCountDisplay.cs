using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class CoinsCountDisplay : MonoBehaviour
{
    private TMP_Text _text;

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
    }
    
    private void _SetCoinsCount(int count)
    {
        _text.SetText("{0}", count);
    }
}
