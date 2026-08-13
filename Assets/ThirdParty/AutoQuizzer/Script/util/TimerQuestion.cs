using System.Collections;
using UnityEngine.UI;
using UnityEngine;

public class TimerQuestion : MonoBehaviour
{
    public Slider sliderTime;
    public int nbSeconds = 10;

    public Color colorDebut;
    public Color colorFin;

    public Image imSlider;

    private float temps;
    private bool pause = false;
    private bool actif = true;

    public GameObject parentReponse;

    [Header("Auto Next")]
    [SerializeField] private WindowManager windowManager;

    private bool timeUpTriggered = false;

    void Start()
    {
        temps = 0f;

        if (windowManager == null)
            windowManager = FindFirstObjectByType<WindowManager>();
    }

    void Update()
    {
        if (!actif || pause)
            return;

        temps += Time.deltaTime;

        float remaining = nbSeconds - temps;
        sliderTime.value = Mathf.Clamp01(remaining / nbSeconds);

        if (imSlider != null)
            imSlider.color = Color.Lerp(colorDebut, colorFin, 1f - sliderTime.value);

        if (!timeUpTriggered && remaining <= 0f)
        {
            timeUpTriggered = true;
            pause = true;
            TimeUp();
        }
    }

    public void Reset(GameObject parent)
    {
        temps = 0f;
        pause = false;
        actif = true;
        timeUpTriggered = false;
        parentReponse = parent;

        if (sliderTime != null)
            sliderTime.value = 1f;
    }

    public void Pause(bool value)
    {
        pause = value;
    }

    public void SetActif(bool value)
    {
        actif = value;
        gameObject.SetActive(value);
    }

    private void TimeUp()
    {
        DesactiverReponse();
        StartCoroutine(AutoNext());
    }

    IEnumerator AutoNext()
    {
        yield return new WaitForSeconds(0.3f);

        if (windowManager != null)
        {
            // Bypass warning panel when timer expires.
            // If a toggle was already selected, WindowManager will save it.
            // If nothing was selected, it will be counted as incorrect.
            windowManager.ProceedWithoutAnswer();
        }
    }

    public void DesactiverReponse()
    {
        if (parentReponse == null)
            return;

        Toggle[] toggles = parentReponse.GetComponentsInChildren<Toggle>();

        foreach (Toggle t in toggles)
            t.interactable = false;
    }
}
