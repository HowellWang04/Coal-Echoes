using UnityEngine;
using UnityEngine.UI;

// Sits on Photo_Thumbnail_Prefab. Album, scrapbook top bar and scrapbook canvas all call Show()
// on photos that carry Echo texts: a slightly warmer frame plus the ECHO ink stamp.
public class EchoPhotoMark : MonoBehaviour
{
    [SerializeField] private Image frameImage;
    [SerializeField] private GameObject stamp;
    // Multiplies the frame's own cream paper colour, so this only warms it a touch; any stronger and it melts into the yellow pages.
    [SerializeField] private Color echoFrameColor = new Color(1f, 0.975f, 0.93f);

    public Transform Stamp => stamp.transform;

    public void Show()
    {
        frameImage.color = echoFrameColor;
        stamp.SetActive(true);
    }
}
