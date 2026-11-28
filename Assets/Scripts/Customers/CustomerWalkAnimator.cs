using UnityEngine;

/// <summary>
/// Процедурная анимация посетителей: ходьба и (для высокой женщины) наклон к окну.
/// Работает без Animator/клипов — кости вращаются кодом вокруг мировой оси «вбок»,
/// поэтому не зависит от того, как запечены локальные оси у моделей Tripo.
///
/// Важно: у костей запоминается их ПОКОЙНАЯ ЛОКАЛЬНАЯ поза, а мировая считается
/// каждый кадр от текущего родителя. Иначе после поворота корня (покупатель
/// разворачивается к окну) кости «смотрели» бы в старую сторону.
///
/// Если у модели нет костей ног (man, woman — там меш привязан к одной кости),
/// остаётся покачивание корпуса: подъём-опускание и лёгкий крен.
/// </summary>
public class CustomerWalkAnimator : MonoBehaviour
{
    [Header("Ноги")]
    [SerializeField] private Transform thighL;
    [SerializeField] private Transform shinL;
    [SerializeField] private Transform footL;

    [SerializeField] private Transform thighR;
    [SerializeField] private Transform shinR;
    [SerializeField] private Transform footR;

    [Header("Руки")]
    [SerializeField] private Transform armL;
    [SerializeField] private Transform armR;

    [Header("Наклон к окну (только высокая женщина)")]
    [SerializeField] private Transform spine;
    [SerializeField] private Transform chest;
    [SerializeField] private Transform neck;
    [SerializeField] private Transform head;

    [Header("Корпус")]
    [Tooltip("Модель, которой качаем корпус. Пусто — найдётся дочерний Model.")]
    [SerializeField] private Transform body;

    [Header("Ходьба")]
    [Tooltip("Длина шага в метрах (два шага — полный цикл).")]
    [SerializeField, Min(0.2f)] private float stepLength = 0.65f;

    [Tooltip("Размах бедра, градусы.")]
    [SerializeField, Range(0f, 60f)] private float legSwing = 26f;

    [Tooltip("Сгиб колена, градусы.")]
    [SerializeField, Range(0f, 90f)] private float kneeBend = 38f;

    [Tooltip("Размах рук, градусы.")]
    [SerializeField, Range(0f, 45f)] private float armSwing = 18f;

    [Tooltip("Подъём корпуса на шаге, метры.")]
    [SerializeField, Range(0f, 0.2f)] private float bobHeight = 0.03f;

    [Tooltip("Крен корпуса, градусы.")]
    [SerializeField, Range(0f, 15f)] private float swayAngle = 2.5f;

    [Tooltip("Наклон корпуса вперёд при ходьбе, градусы.")]
    [SerializeField, Range(0f, 20f)] private float walkLean = 3.5f;

    [Header("Наклон к окну")]
    [SerializeField, Range(0f, 60f)] private float leanSpine = 34f;
    [SerializeField, Range(0f, 60f)] private float leanChest = 22f;
    [SerializeField, Range(0f, 60f)] private float leanHead = 6f;
    [SerializeField, Range(0f, 30f)] private float leanArms = 10f;
    [SerializeField, Min(0.1f)] private float leanDuration = 1.2f;

    [Tooltip("Наклоняется к окну. Включено только у высокой женщины.")]
    [SerializeField] private bool leanAtWindow = false;

    [Tooltip("Смотреть прямо на игрока во время наклона.")]
    [SerializeField] private bool lookAtPlayer = false;

    [Tooltip("Жуткий наклон головы набок, градусы.")]
    [SerializeField, Range(-30f, 30f)] private float headTilt = 9f;

    [Tooltip("Насколько просаживается вниз при наклоне, метры.")]
    [SerializeField, Range(0f, 1.5f)] private float leanDrop = 0.35f;

    [Tooltip("На кого смотреть. Пусто — главная камера.")]
    [SerializeField] private Transform lookTarget;

    // Пара «кость + её покойная локальная поза».
    private class Joint
    {
        public Transform Bone;
        public Quaternion Rest;

        public Joint(Transform bone)
        {
            Bone = bone;
            Rest = bone != null ? bone.localRotation : Quaternion.identity;
        }

        // Доворот кости на угол вокруг мировой оси, от текущей ориентации родителя.
        public void Apply(Vector3 axis, float angle)
        {
            if (Bone == null) return;

            Quaternion parent = Bone.parent != null ? Bone.parent.rotation : Quaternion.identity;
            Bone.rotation = Quaternion.AngleAxis(angle, axis) * (parent * Rest);
        }
    }

    private Joint jointThighL, jointShinL, jointFootL;
    private Joint jointThighR, jointShinR, jointFootR;
    private Joint jointArmL, jointArmR;
    private Joint jointSpine, jointChest, jointNeck, jointHead;

    private Vector3 baseBodyPosition;
    private Quaternion baseBodyRotation;

    // Куда «смотрит» кость головы в её локальных осях (считаем от направления корпуса).
    private Vector3 headLocalForward = Vector3.forward;

    private bool cached;
    private Vector3 lastPosition;
    private float phase;
    private float walkBlend;
    private float leanTarget;
    private float leanCurrent;

    /// <summary>Сейчас у окна (true) или уходит (false) — включает/выключает наклон.</summary>
    public void SetWindowLean(bool atWindow)
    {
        if (!leanAtWindow) return;

        leanTarget = atWindow ? 1f : 0f;
    }

    private void Awake()
    {
        Cache();
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
    }

    private void Update()
    {
        if (!cached) Cache();

        float dt = Mathf.Max(0.0001f, Time.deltaTime);

        // движение считаем по факту смещения — не важно, кто и как двигает объект
        Vector3 position = transform.position;
        Vector3 delta = position - lastPosition;
        lastPosition = position;

        float distance = delta.magnitude;
        float speed = distance / dt;

        float targetBlend = speed > 0.15f ? 1f : 0f;
        walkBlend = Mathf.MoveTowards(walkBlend, targetBlend, dt * 3f);

        phase += (distance / stepLength) * Mathf.PI;

        // наклон плавно набирается и так же плавно уходит
        leanCurrent = Mathf.MoveTowards(leanCurrent, leanTarget, dt / Mathf.Max(0.1f, leanDuration));

        ApplyPose(phase, walkBlend, leanCurrent);
    }

    /// <summary>Применить позу вручную (используется анимацией и для превью).</summary>
    public void ApplyPose(float walkPhase, float blend, float lean)
    {
        if (!cached) Cache();

        Vector3 side = transform.right; // мировая ось «вбок» — вокруг неё качаются конечности

        float p = walkPhase;
        float b = Mathf.Clamp01(blend);
        float l = Mathf.Clamp01(lean);

        float legsLean = -leanSpine * 0.35f * l;

        // Ноги: бедро вперёд-назад, колено подгибается на замахе.
        jointThighL.Apply(side, Mathf.Sin(p) * legSwing * b - walkLean * b + legsLean);
        jointThighR.Apply(side, Mathf.Sin(p + Mathf.PI) * legSwing * b - walkLean * b + legsLean);

        jointShinL.Apply(side, Mathf.Max(0f, Mathf.Sin(p - 1.1f)) * kneeBend * b);
        jointShinR.Apply(side, Mathf.Max(0f, Mathf.Sin(p + Mathf.PI - 1.1f)) * kneeBend * b);

        jointFootL.Apply(side, -Mathf.Sin(p) * legSwing * 0.4f * b);
        jointFootR.Apply(side, -Mathf.Sin(p + Mathf.PI) * legSwing * 0.4f * b);

        // Руки качаются в противофазе с ногами.
        jointArmL.Apply(side, -Mathf.Sin(p) * armSwing * b - leanArms * l);
        jointArmR.Apply(side, -Mathf.Sin(p + Mathf.PI) * armSwing * b - leanArms * l);

        // Наклон к окну: сгиб в поясе и груди.
        // Положительный угол вокруг transform.right = наклон вперёд.
        jointSpine.Apply(side, leanSpine * l);
        jointChest.Apply(side, leanChest * l);
        jointNeck.Apply(side, leanHead * 0.5f * l);

        // Голова: при наклоне разворачиваем её прямо на игрока (жуть).
        jointHead.Apply(side, leanHead * 0.5f * l);
        AimHeadAtPlayer(l);

        // Корпус: покачивание при ходьбе (работает и для моделей без костей ног).
        if (body != null)
        {
            float bob = Mathf.Abs(Mathf.Sin(p)) * bobHeight * b;
            float roll = Mathf.Sin(p) * swayAngle * b;
            float pitch = walkLean * b * 0.5f + leanSpine * 0.25f * l;

            // при наклоне она ещё и приседает — голова уходит в проём окна
            body.localPosition = baseBodyPosition + transform.up * (bob - leanDrop * l);
            body.localRotation = baseBodyRotation
                * Quaternion.AngleAxis(roll, Vector3.forward)
                * Quaternion.AngleAxis(pitch, Vector3.right);
        }
    }

    // Развернуть голову так, чтобы она смотрела ровно на игрока, плюс жуткий наклон набок.
    private void AimHeadAtPlayer(float lean)
    {
        if (!lookAtPlayer || lean <= 0.01f) return;

        Transform bone = jointHead.Bone;
        if (bone == null) return;

        Transform target = lookTarget;
        if (target == null && Camera.main != null) target = Camera.main.transform;
        if (target == null) return;

        Vector3 toPlayer = target.position - bone.position;
        if (toPlayer.sqrMagnitude < 0.0001f) return;
        toPlayer.Normalize();

        Vector3 headForward = bone.rotation * headLocalForward;

        // Доворачиваем голову из её текущего направления в сторону игрока.
        Quaternion aimed = Quaternion.FromToRotation(headForward, toPlayer) * bone.rotation;

        // Наклон головы набок — вокруг направления взгляда.
        aimed = Quaternion.AngleAxis(headTilt, toPlayer) * aimed;

        bone.rotation = Quaternion.Slerp(bone.rotation, aimed, Mathf.Clamp01(lean));
    }

    private void Cache()
    {
        if (body == null)
        {
            Transform found = transform.Find("Model");
            if (found != null) body = found;
        }

        jointThighL = new Joint(thighL);
        jointShinL = new Joint(shinL);
        jointFootL = new Joint(footL);
        jointThighR = new Joint(thighR);
        jointShinR = new Joint(shinR);
        jointFootR = new Joint(footR);

        jointArmL = new Joint(armL);
        jointArmR = new Joint(armR);

        jointSpine = new Joint(spine);
        jointChest = new Joint(chest);
        jointNeck = new Joint(neck);
        jointHead = new Joint(head);

        if (body != null)
        {
            baseBodyPosition = body.localPosition;
            baseBodyRotation = body.localRotation;
        }

        // Запоминаем, куда смотрит кость головы в локальных осях (инвариант к развороту корня).
        if (jointHead.Bone != null)
            headLocalForward = Quaternion.Inverse(jointHead.Bone.rotation) * transform.forward;

        cached = true;
    }
}
