using UnityEngine;

public class SpaceBus : MonoBehaviour
{
    [Header("Точки маршруту")]
    [SerializeField] Transform approachPoint; // Звідки прилітає (збоку або зверху в космосі)
    [SerializeField] Transform stopPoint;     // Де зупиняється біля SpawnPoint
    [SerializeField] Transform departPoint;   // Куди відлітає в кінці зміни

    [Header("Візуал (опціонально)")]
    [SerializeField] GameObject visualRoot;   // Контейнер моделі автобуса, щоб ховати між змінами

    [Header("Налаштування руху")]
    [SerializeField] float arriveDuration = 2.0f;
    [SerializeField] float departDuration = 2.2f;
    [SerializeField] float maxBoardingWait = 15f; // аварійний ліміт очікування посадки
    [SerializeField] float hoverHeight = 0.08f;
    [SerializeField] float hoverSpeed = 2.2f;

    enum State { Hidden, Arriving, Parked, Departing }

    State _state = State.Hidden;
    float _timer;
    float _boardingTimer;
    bool _wasShift;
    Vector3 _startPos;
    Quaternion _startRot;

    void Start()
    {
        if (approachPoint != null)
        {
            transform.position = approachPoint.position;
            transform.rotation = approachPoint.rotation;
        }

        SetVisualActive(false);
    }

    void Update()
    {
        bool isShift = GameFlow.Phase == GamePhase.Shift;

        // Автоматичний запуск при старті та завершенні зміни
        if (isShift && !_wasShift) Arrive();
        else if (!isShift && _wasShift) Depart();
        _wasShift = isShift;

        switch (_state)
        {
            case State.Arriving:
                UpdateArriving();
                break;

            case State.Parked:
                UpdateParked();
                break;

            case State.Departing:
                UpdateDeparting();
                break;
        }
    }

    public void Arrive()
    {
        if (approachPoint == null || stopPoint == null) return;

        transform.position = approachPoint.position;
        transform.rotation = approachPoint.rotation;
        _startPos = approachPoint.position;
        _startRot = approachPoint.rotation;

        _timer = 0f;
        _state = State.Arriving;
        SetVisualActive(true);
    }

    public void Depart()
    {
        if (_state == State.Hidden || _state == State.Departing || departPoint == null) return;

        _startPos = transform.position;
        _startRot = transform.rotation;

        _boardingTimer = 0f;
        _timer = 0f;
        _state = State.Departing;
    }

    void UpdateArriving()
    {
        _timer += Time.deltaTime;
        float t = Mathf.Clamp01(_timer / Mathf.Max(0.01f, arriveDuration));

        // EaseOutCubic: швидкий підліт і плавне гальмування перед зупинкою
        float eased = 1f - Mathf.Pow(1f - t, 3f);

        transform.position = Vector3.LerpUnclamped(_startPos, stopPoint.position, eased);
        transform.rotation = Quaternion.Slerp(_startRot, stopPoint.rotation, eased);

        if (t >= 1f)
            _state = State.Parked;
    }

    void UpdateParked()
    {
        if (stopPoint == null) return;

        // Легке зависання на працюючих двигунах
        float bob = Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;
        transform.position = stopPoint.position + Vector3.up * bob;
        transform.rotation = stopPoint.rotation;
    }

    void UpdateDeparting()
    {
        // Чекаємо, доки всі прибульці дійдуть до точки посадки й зникнуть
        if (FindFirstObjectByType<Alien>() != null && _boardingTimer < maxBoardingWait)
        {
            _boardingTimer += Time.deltaTime;
            UpdateParked();
            return;
        }

        _timer += Time.deltaTime;
        float t = Mathf.Clamp01(_timer / Mathf.Max(0.01f, departDuration));

        // EaseInCubic: плавний старт із місця та розгін у космос
        float eased = t * t * t;

        transform.position = Vector3.LerpUnclamped(_startPos, departPoint.position, eased);
        transform.rotation = Quaternion.Slerp(_startRot, departPoint.rotation, eased);

        if (t >= 1f)
        {
            _state = State.Hidden;
            SetVisualActive(false);
        }
    }

    void SetVisualActive(bool active)
    {
        if (visualRoot != null)
            visualRoot.SetActive(active);
    }
}