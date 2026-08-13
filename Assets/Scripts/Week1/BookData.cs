using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class book : MonoBehaviour
{
    [SerializeField] private float pageSpeed = 0.5f;
    [SerializeField] private List<Transform> pages;

    [SerializeField] private GameObject backButton;
    [SerializeField] private GameObject forwardButton;

    private int index = 0;
    private bool rotate = false;

    private void Start()
    {
        InitialState();
    }

    public void InitialState()
    {
        rotate = false;
        index = 0;

        for (int i = 0; i < pages.Count; i++)
        {
            pages[i].localRotation = Quaternion.identity;
            pages[i].SetSiblingIndex(i);
        }

        // Unang page nasa ibabaw
        if (pages.Count > 0)
            pages[0].SetAsLastSibling();

        if (backButton != null)
            backButton.SetActive(false);

        if (forwardButton != null)
            forwardButton.SetActive(true);
    }

    public void RotateForward()
    {
        if (rotate)
            return;

        if (index >= pages.Count)
            return;

        ForwardButtonActions();

        pages[index].SetAsLastSibling();

        StartCoroutine(Rotate(180f, true));
    }

    public void RotateBack()
    {
        if (rotate)
            return;

        if (index <= 0)
            return;

        index--;

        BackButtonActions();

        pages[index].SetAsLastSibling();

        StartCoroutine(Rotate(0f, false));
    }

    private void ForwardButtonActions()
    {
        if (backButton != null)
            backButton.SetActive(true);

        if (index >= pages.Count - 1 && forwardButton != null)
            forwardButton.SetActive(false);
    }

    private void BackButtonActions()
    {
        if (forwardButton != null)
            forwardButton.SetActive(true);

        if (index <= 0 && backButton != null)
            backButton.SetActive(false);
    }

    private IEnumerator Rotate(float angle, bool forward)
    {
        rotate = true;

        float value = 0f;
        Quaternion targetRotation = Quaternion.Euler(0, angle, 0);

        while (Quaternion.Angle(pages[index].rotation, targetRotation) > 0.1f)
        {
            value += Time.deltaTime * pageSpeed;

            pages[index].rotation = Quaternion.Slerp(
                pages[index].rotation,
                targetRotation,
                value);

            yield return null;
        }

        pages[index].rotation = targetRotation;

        if (forward)
            index++;

        rotate = false;
    }
}