using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 掛在 Player 上：武器切換、攻擊、拾取、武器欄 UI
public class CombatController : MonoBehaviour
{
    public Transform cam;
    public GameObject stonePrefab;

    [Header("木棍")]
    public float stickRange = 2.2f;
    public float stickAngle = 60f;      // 視線前方多大角度內算打中
    public float stickCooldown = 0.5f;

    [Header("石頭")]
    public int maxStones = 20;
    public int startStones = 5;
    public float throwSpeed = 15f;
    public float throwCooldown = 0.4f;

    [Header("互動")]
    public float interactRange = 3.5f;
    public float interactAngle = 20f; // 視線中心往外多大角度內都算瞄準到（越大越好撿）

    [Header("UI")]
    public Image stickSlot, stoneSlot;
    public TMP_Text stoneCountText, promptText;
    public WeaponViewmodel view; // 手上武器的外觀（可留空）
    public string pickupGamepad = "按 X 拾取";
    public string pickupKeyboard = "按 F 拾取";
    public Color selectedColor = Color.white;
    public Color normalColor = new Color(1f, 1f, 1f, 0.4f);

    public int StoneCount { get; private set; }

    bool useStick = true;
    float nextAttackTime;
    Pickup target;
    InputAction attack, switchWeapon, interact;

    void Awake()
    {
        attack = new InputAction("Attack");
        attack.AddBinding("<Gamepad>/rightTrigger");
        attack.AddBinding("<Keyboard>/space");
        attack.AddBinding("<Mouse>/leftButton"); // 筆電用滑鼠左鍵攻擊

        switchWeapon = new InputAction("Switch");
        switchWeapon.AddBinding("<Gamepad>/leftShoulder");
        switchWeapon.AddBinding("<Gamepad>/rightShoulder");
        switchWeapon.AddBinding("<Keyboard>/q");
        switchWeapon.AddBinding("<Keyboard>/e"); // R 被組員的重新開始佔用，改回 Q / E

        interact = new InputAction("Interact");
        interact.AddBinding("<Gamepad>/buttonWest");   // Xbox 的 X
        interact.AddBinding("<Keyboard>/f");
    }

    void OnEnable()  { attack.Enable(); switchWeapon.Enable(); interact.Enable(); }
    void OnDisable() { attack.Disable(); switchWeapon.Disable(); interact.Disable(); }

    void Start()
    {
        StoneCount = Mathf.Min(startStones, maxStones);
        RefreshUI();
    }

    void Update()
    {
        if (switchWeapon.WasPressedThisFrame())
        {
            useStick = !useStick;
            RefreshUI();
        }

        if (attack.WasPressedThisFrame() && Time.time >= nextAttackTime)
        {
            if (useStick) SwingStick();
            else ThrowStone();
        }

        UpdateInteract();
    }

    void SwingStick()
    {
        nextAttackTime = Time.time + stickCooldown;
        if (view != null) view.Swing();
        var hitCats = new System.Collections.Generic.HashSet<CatHealth>();

        foreach (var col in Physics.OverlapSphere(cam.position, stickRange))
        {
            var cat = col.GetComponentInParent<CatHealth>();
            if (cat == null || hitCats.Contains(cat)) continue;

            Vector3 dir = cat.transform.position - cam.position;
            if (Vector3.Angle(cam.forward, dir) <= stickAngle)
            {
                hitCats.Add(cat);
                cat.HitByStick();
            }
        }
    }

    void ThrowStone()
    {
        if (StoneCount <= 0) return;
        nextAttackTime = Time.time + throwCooldown;
        StoneCount--;
        RefreshUI();
        if (view != null) view.Throw();

        var stone = Instantiate(stonePrefab, cam.position + cam.forward * 0.6f, Quaternion.identity);
        stone.GetComponent<Rigidbody>().linearVelocity = cam.forward * throwSpeed; // Unity 2022 以前請改成 velocity
    }

    void UpdateInteract()
    {
        target = null;

        // 找範圍內所有可撿的東西，挑「最靠近視線中心」的那個
        // （不用射線，不會被玩家自己的碰撞體、門的觸發區或太小的碰撞體擋住）
        float bestAngle = interactAngle;
        var cols = Physics.OverlapSphere(cam.position, interactRange, ~0, QueryTriggerInteraction.Collide);
        foreach (var col in cols)
        {
            var p = col.GetComponentInParent<Pickup>();
            if (p == null) continue;

            Vector3 dir = col.bounds.center - cam.position;
            float angle = Vector3.Angle(cam.forward, dir);
            if (angle < bestAngle)
            {
                bestAngle = angle;
                target = p;
            }
        }

        if (promptText != null)
            promptText.text = target == null ? ""
                : (Gamepad.current != null ? pickupGamepad : pickupKeyboard);

        if (target != null && interact.WasPressedThisFrame())
            target.Collect(this);
    }

    // 石頭已滿時回傳 false，撿取就不會成功
    public bool AddStones(int amount)
    {
        if (StoneCount >= maxStones) return false;
        StoneCount = Mathf.Min(StoneCount + amount, maxStones);
        RefreshUI();
        return true;
    }

    void RefreshUI()
    {
        if (stickSlot != null) stickSlot.color = useStick ? selectedColor : normalColor;
        if (stoneSlot != null) stoneSlot.color = useStick ? normalColor : selectedColor;
        if (stoneCountText != null) stoneCountText.text = StoneCount + "/" + maxStones;
        if (view != null) view.Refresh(useStick, StoneCount > 0);
    }
}