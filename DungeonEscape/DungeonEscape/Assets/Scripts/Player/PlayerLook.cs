using UnityEngine;
using UnityEngine.InputSystem;

// 마우스로 둘러보기 + 마우스 잠금
// (ESC는 PauseMenu가 맡음. 창 밖을 눌러 마우스가 풀렸을 때만 클릭으로 다시 잠금)
[DefaultExecutionOrder(-100)]
public class PlayerLook : MonoBehaviour
{
    [Header("데이터")]
    public CameraData cameraData;

    [Header("연결")]
    public Transform cameraTarget;

    InputSystem_Actions actions;
    int lockedFrame = -1;                // 마우스를 잠근 프레임 번호

    public float Yaw { get; private set; }
    public float Pitch { get; private set; }

    // 공격 등 행동을 해도 되는지: 마우스가 잠겨 있고, 방금 잠근 클릭이 아닐 때만
    public bool CanAct => Cursor.lockState == CursorLockMode.Locked && Time.frameCount != lockedFrame;

    void Awake()
    {
        actions = new InputSystem_Actions();
        Yaw = transform.eulerAngles.y;

        if (cameraData == null)
            Debug.LogError("PlayerLook: Camera Data 칸에 CameraData를 넣어 주세요.");
    }

    void OnEnable()  { actions.Player.Enable(); }
    void OnDisable() { actions.Player.Disable(); }

    void Start()
    {
        if (!TitleScreen.IsShowing) SetLocked(true);   // 시작 화면이면 마우스를 풀어 둠 (버튼을 눌러야 해서)
    }

    void Update()
    {
        if (!PauseMenu.IsOpen && !TitleScreen.IsShowing && !UpgradeScreen.IsOpen && Cursor.lockState != CursorLockMode.Locked && Mouse.current.leftButton.wasPressedThisFrame)
            SetLocked(true);

        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 look = actions.Player.Look.ReadValue<Vector2>();
        float sens = cameraData.sensitivity * GameSettings.Sensitivity;   // 설정창의 감도 배율
        Yaw += look.x * sens;
        Pitch -= look.y * sens;
        Pitch = Mathf.Clamp(Pitch, -cameraData.maxUpAngle, cameraData.maxDownAngle);
    }

    void LateUpdate()
    {
        cameraTarget.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
    }

    // 보는 방향을 코드로 정하기 (발표 사진 자동 촬영용)
    public void SetView(float yaw, float pitch)
    {
        Yaw = yaw;
        Pitch = Mathf.Clamp(pitch, -cameraData.maxUpAngle, cameraData.maxDownAngle);
    }

    public void SetLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        if (locked) lockedFrame = Time.frameCount;     // 이 프레임의 클릭은 공격으로 안 침
    }
}