using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class WaveExit : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float walkSpeed = 3.6f;
    [SerializeField, Min(.1f)] private float interactionRadius = .56f;
    private const float PixelsPerUnit = 100f;
    private RectTransform arena, door;
    private RawImage doorImage, original, walker;
    private Rigidbody2D body;
    private FighterSheets art;
    private bool left;
    private float animationAge;
    private Vector2 lastPosition;
    private Texture2D lastSheet;
    private bool active;
    private Vector2 input;

    public bool InReach => active && Vector2.Distance(body.position, DoorPosition) <= interactionRadius;
    private Vector2 DoorPosition => (Vector2)arena.InverseTransformPoint(door.position) / PixelsPerUnit;

    private void Awake()
    {
        door = (RectTransform)transform;
        arena = (RectTransform)door.parent;
        doorImage = GetComponent<RawImage>();
        doorImage.color = Color.gray;
    }

    internal void Unlock(RawImage hero, FighterSheets sheets)
    {
        original = hero;
        art = sheets;
        Canvas.ForceUpdateCanvases();
        if (!walker)
        {
            var go = new GameObject("Walking Hero", typeof(RectTransform), typeof(LayoutElement), typeof(RawImage));
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            walker = go.GetComponent<RawImage>();
            walker.raycastTarget = false;
            walker.rectTransform.SetParent(arena, false);
            // Simulate in metres independently of the canvas camera and screen scale.
            body = new GameObject("Walking Hero Physics").AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.freezeRotation = true;
        }
        walker.gameObject.SetActive(true);
        walker.rectTransform.sizeDelta = hero.rectTransform.rect.size;
        lastPosition = (Vector2)arena.InverseTransformPoint(hero.rectTransform.position) / PixelsPerUnit;
        body.simulated = true;
        body.position = lastPosition;
        left = false;
        lastSheet = null;
        walker.rectTransform.localPosition = lastPosition * PixelsPerUnit;
        walker.texture = art.idle;
        new FighterArt.Pose(art.idle, false, true).Draw(walker, 0);
        original.enabled = false;
        doorImage.color = Color.white;
        active = true;
        input = Vector2.zero;
    }

    private void Update()
    {
        if (!active) return;
        var keys = Keyboard.current;
        input = keys == null ? Vector2.zero : new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
            keys.wKey.ReadValue() - keys.sKey.ReadValue()).normalized;
    }

    private void FixedUpdate()
    {
        if (!active) return;
        var next = body.position + input * (walkSpeed * Time.fixedDeltaTime);
        Rect bounds = arena.rect;
        float inset = Mathf.Min(24f, bounds.width / 4f, bounds.height / 4f);
        next.x = Mathf.Clamp(next.x, (bounds.xMin + inset) / PixelsPerUnit, (bounds.xMax - inset) / PixelsPerUnit);
        next.y = Mathf.Clamp(next.y, (bounds.yMin + inset) / PixelsPerUnit, (bounds.yMax - inset) / PixelsPerUnit);
        body.MovePosition(next);
    }

    private void LateUpdate()
    {
        if (!active) return;
        Vector2 delta = body.position - lastPosition;
        if (Mathf.Abs(delta.x) > .001f) left = delta.x < 0f;
        // Read held movement between physics ticks so animation stays continuous at high frame rates.
        var sheet = input != Vector2.zero ? art.walk : art.idle;
        animationAge = sheet == lastSheet ? animationAge + Time.deltaTime : 0f;
        new FighterArt.Pose(sheet, left, true).Draw(walker, animationAge);
        walker.rectTransform.localPosition = body.position * PixelsPerUnit;
        lastPosition = body.position;
        lastSheet = sheet;
    }

    internal void Enter()
    {
        active = false;
        if (body) body.simulated = false;
        if (walker) walker.gameObject.SetActive(false);
    }

    internal void LockDoor()
    {
        if (original) original.enabled = true;
        doorImage.color = Color.gray;
    }

    private void OnDestroy()
    {
        if (body) Destroy(body.gameObject);
    }
}
