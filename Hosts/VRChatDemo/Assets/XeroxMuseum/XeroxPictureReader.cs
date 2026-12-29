// Local UI for the Xerox museum. The graph and effect switches stay independent.
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class XeroxPictureReader : UdonSharpBehaviour
{
    public GameObject panel;
    public GameObject launch;
    public GameObject live;
    public BoxCollider playHit;
    public ScrollRect scroll;
    public RawImage picture;
    public Text status;
    public Texture2D[] pictures;
    public float[] aspects;
    public string[] headings;
    private bool scheduled;
    private Vector2 lastPosition;
    private bool moved;
    private int current;
    private float magnification;

    public void ReadPicture()
    {
        panel.SetActive(true);
        launch.SetActive(false);
        playHit.enabled = false;
        ShowPicture(live.activeSelf ? 1 : 0);
        if (scheduled) return;
        scheduled = true;
        SendCustomEventDelayedSeconds(nameof(CheckRange), 2f);
    }

    public void ClosePicture()
    {
        panel.SetActive(false);
        playHit.enabled = true;
        launch.SetActive(true);
    }

    public void CheckRange()
    {
        if (!panel.activeSelf) { scheduled = false; return; }
        if (Vector3.Distance(Networking.LocalPlayer.GetPosition(), transform.position) > 8f)
        {
            scheduled = false;
            ClosePicture();
            return;
        }
        SendCustomEventDelayedSeconds(nameof(CheckRange), 2f);
    }

    public void UdonImage() { ShowPicture(0); }
    public void EffectImage() { ShowPicture(1); }
    public void PreviewImage() { ShowPicture(2); }
    public void FitImage() { Resize(1f); }
    public void ZoomIn() { Resize(Mathf.Min(magnification * 2f, 32f)); }
    public void ZoomOut() { Resize(Mathf.Max(magnification * .5f, 1f)); }

    private void ShowPicture(int index)
    {
        current = index;
        picture.texture = pictures[index];
        FitImage();
    }

    // The source aspect survives power-of-two GPU texture imports.
    private void Resize(float next)
    {
        RectTransform content = scroll.content;
        Vector2 view = scroll.viewport.sizeDelta;
        float ratio = aspects[current];
        float height = Mathf.Min(view.y, view.x / ratio) * next;
        Vector2 size = new Vector2(height * ratio, height);
        Vector2 edge = Vector2.Max((size - view) * .5f, Vector2.zero);
        Vector2 point = Vector2.zero;
        // When zooming from Fit, start on a populated section of the graph.
        // After the visitor pans, keep their chosen centre through further zooms.
        if (next <= 1f) moved = false;
        else if ((lastPosition - content.anchoredPosition).sqrMagnitude >= 1f) moved = true;
        if (next > 1f && !moved)
        {
            if (current == 0) point = new Vector2(.08f * size.x, -.13f * size.y);
            if (current == 1) point = new Vector2(.46f * size.x, -.45f * size.y);
        }
        else if (magnification > 1f)
        {
            Vector2 oldEdge = (content.sizeDelta - view) * .5f;
            Vector2 previous = content.anchoredPosition;
            point = previous * (next / magnification);
            if (oldEdge.x > 0 && Mathf.Abs(previous.x - oldEdge.x) < 1f) point.x = edge.x;
            if (oldEdge.y > 0 && Mathf.Abs(previous.y + oldEdge.y) < 1f) point.y = -edge.y;
        }

        scroll.velocity = Vector2.zero;
        content.sizeDelta = size;
        content.anchoredPosition = Vector2.Min(edge, Vector2.Max(-edge, point));
        lastPosition = content.anchoredPosition;
        magnification = next;
        status.text = headings[current] + "    /    " + (int)next + "x";
    }
}
