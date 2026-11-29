using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class CutsceneSetConfig
{
    public string label;                        // e.g., "0 - Intro (Greenland)"
    public GameObject dioramaSetRoot;           // Parent holding the 3D set, VCams, and Director
    public PlayableDirector director;
    public Material skyboxMaterial;             // Custom skybox for this diorama

    [Header("Directional Light Settings")]
    [Tooltip("Option A: Assign a dedicated Directional Light inside this diorama set (auto-toggles on/off).")]
    public Light dioramaDirectionalLight;
    [Tooltip("Option B: Used if 'Diorama Directional Light' is left empty—rotates and tints the shared scene Directional Light.")]
    public Vector3 lightEulerRotation = new Vector3(50f, -30f, 0f);
    public Color lightColor = Color.white;
    public float lightIntensity = 1.0f;

    [Header("Progression & Loading Recap")]
    public string flagToSetOnFinish;            // e.g., "introWatched", "watchedU33Cutscene"
    [TextArea(3, 6)]
    public string loadingRecapSummary;          // Story recap shown while loading the next scene
}

/// <summary>
/// Plays the appropriate Timeline & Cinemachine cutscene in 04_TransitionCutscene,
/// swaps 3D diorama sets, skyboxes, and directional lighting, displays subtitles,
/// allows skipping, and shows a story recap loading screen.
/// </summary>
public class TransitionCutsceneController : MonoBehaviour
{
    [Header("Cutscene Sets (0 = Intro, 1 = L1->L2, 2 = L2->L3, 3 = L3 Ending)")]
    public CutsceneSetConfig[] cutsceneSets;

    [Header("Shared Scene Directional Light (Optional)")]
    [Tooltip("Assign the main scene Directional Light if using Option B (shared light rotation/color/intensity).")]
    public Light sceneDirectionalLight;

    [Header("Subtitles & Skip UI")]
    public TextMeshProUGUI subtitleText;
    public Button skipCutsceneButton;
    public KeyCode skipKey = KeyCode.Space;

    [Header("Loading Recap Screen UI (In 04_TransitionCutscene)")]
    public GameObject loadingRecapPanel;
    public TextMeshProUGUI recapStoryText;
    public Slider loadingProgressBar;
    public float minRecapDisplaySeconds = 4.0f;

    private CutsceneSetConfig activeSet;
    private string destinationScene = "00_MainMenu";
    private bool isFinishing = false;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (loadingRecapPanel != null) loadingRecapPanel.SetActive(false);
        if (subtitleText != null) subtitleText.text = "";

        int cutsceneIndex = 0;
        if (StoryStateManager.Instance != null)
        {
            cutsceneIndex = StoryStateManager.Instance.cutsceneToPlay;
            destinationScene = StoryStateManager.Instance.postCutsceneDestinationScene;
        }

        cutsceneIndex = Mathf.Clamp(cutsceneIndex, 0, cutsceneSets.Length - 1);

        // Disable all diorama sets and per-set directional lights first
        for (int i = 0; i < cutsceneSets.Length; i++)
        {
            if (cutsceneSets[i].dioramaSetRoot != null)
                cutsceneSets[i].dioramaSetRoot.SetActive(false);
            if (cutsceneSets[i].director != null)
                cutsceneSets[i].director.gameObject.SetActive(false);
            if (cutsceneSets[i].dioramaDirectionalLight != null)
                cutsceneSets[i].dioramaDirectionalLight.gameObject.SetActive(false);
        }

        // Activate only the chosen set, skybox, directional light, and PlayableDirector
        activeSet = cutsceneSets[cutsceneIndex];

        ApplyEnvironmentAndLighting(activeSet);

        if (activeSet.dioramaSetRoot != null)
            activeSet.dioramaSetRoot.SetActive(true);

        if (skipCutsceneButton != null)
            skipCutsceneButton.onClick.AddListener(FinishCutscene);

        if (activeSet.director != null)
        {
            activeSet.director.gameObject.SetActive(true);
            activeSet.director.stopped += OnTimelineFinished;
            activeSet.director.Play();
        }
        else
        {
            FinishCutscene();
        }
    }

    private void ApplyEnvironmentAndLighting(CutsceneSetConfig set)
    {
        if (set.skyboxMaterial != null)
        {
            RenderSettings.skybox = set.skyboxMaterial;
        }

        // Option A: Dedicated Directional Light per diorama set
        if (set.dioramaDirectionalLight != null)
        {
            if (sceneDirectionalLight != null)
                sceneDirectionalLight.gameObject.SetActive(false);

            set.dioramaDirectionalLight.gameObject.SetActive(true);
            RenderSettings.sun = set.dioramaDirectionalLight;
        }
        // Option B: Shared scene Directional Light adjusted per diorama
        else if (sceneDirectionalLight != null)
        {
            sceneDirectionalLight.gameObject.SetActive(true);
            sceneDirectionalLight.transform.rotation = Quaternion.Euler(set.lightEulerRotation);
            sceneDirectionalLight.color = set.lightColor;
            sceneDirectionalLight.intensity = set.lightIntensity;
            RenderSettings.sun = sceneDirectionalLight;
        }

        DynamicGI.UpdateEnvironment();
    }

    private void Update()
    {
        if (!isFinishing && Input.GetKeyDown(skipKey))
        {
            FinishCutscene();
        }
    }

    /// <summary>
    /// Target method for Timeline Signal Receivers to display subtitles.
    /// </summary>
    public void SetSubtitle(string line)
    {
        if (subtitleText != null)
            subtitleText.text = line;
    }

    private void OnTimelineFinished(PlayableDirector director)
    {
        FinishCutscene();
    }

    public void FinishCutscene()
    {
        if (isFinishing) return;
        isFinishing = true;

        if (activeSet != null && activeSet.director != null)
        {
            activeSet.director.stopped -= OnTimelineFinished;
            activeSet.director.Stop();
        }

        if (skipCutsceneButton != null) skipCutsceneButton.gameObject.SetActive(false);
        if (subtitleText != null) subtitleText.text = "";

        if (StoryStateManager.Instance != null && !string.IsNullOrEmpty(activeSet.flagToSetOnFinish))
        {
            StoryStateManager.Instance.SetFlag(activeSet.flagToSetOnFinish);
        }

        StartCoroutine(LoadDestinationWithRecap());
    }

    private IEnumerator LoadDestinationWithRecap()
    {
        if (loadingRecapPanel != null)
        {
            loadingRecapPanel.SetActive(true);
            if (recapStoryText != null)
                recapStoryText.text = activeSet != null ? activeSet.loadingRecapSummary : "";
        }

        float timer = 0f;
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(destinationScene);
        asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone)
        {
            timer += Time.deltaTime;
            float loadProgress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(timer / minRecapDisplaySeconds);

            if (loadingProgressBar != null)
                loadingProgressBar.value = Mathf.Min(loadProgress, timeProgress);

            if (asyncLoad.progress >= 0.9f && timer >= minRecapDisplaySeconds)
            {
                asyncLoad.allowSceneActivation = true;
            }
            yield return null;
        }
    }
}