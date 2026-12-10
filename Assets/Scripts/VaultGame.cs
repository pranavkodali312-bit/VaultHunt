using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Vault Hunt - single vault version.
// Tap the dials to pick colours, tap the button to test your guess.
// Feedback lights: green = right colour & place, yellow = right colour wrong place, red = not in code.
public class VaultGame : MonoBehaviour
{
    [Header("Scene references (drag these in)")]
    public Camera arCamera;            // the Camera component on the ARCamera object
    public Transform[] dials;          // 3 cylinders
    public Renderer[] feedbackLights;  // 3 spheres
    public Transform submitButton;     // the button cylinder
    public GameObject[] attemptCubes;  // 5 cubes, bottom to top
    public Transform door;
    public GameObject gem;

    [Header("Settings")]
    public Color[] palette = { Color.cyan, Color.magenta, new Color(1f, 0.5f, 0f), Color.white };
    public Color idleColor = new Color(0.15f, 0.15f, 0.15f);
    public Color exactColor = Color.green;
    public Color presentColor = Color.yellow;
    public Color absentColor = Color.red;
    public float doorLift = 0.3f;

    int[] secret;      // the hidden code (indices into palette)
    int[] guess;       // what the dials currently show
    int attemptsLeft;
    bool gameOver;
    bool doorOpen;
    Vector3 doorClosedPos;

    void Start()
    {
        doorClosedPos = door.localPosition;
        ResetGame();
    }

    // Also hooked up to the UI Reset button
    public void ResetGame()
    {
        int slots = dials.Length;
        secret = new int[slots];
        guess = new int[slots];

        for (int i = 0; i < slots; i++)
        {
            secret[i] = Random.Range(0, palette.Length);
            guess[i] = 0;
            SetColor(dials[i].GetComponent<Renderer>(), palette[0]);
            SetColor(feedbackLights[i], idleColor);
        }

        attemptsLeft = attemptCubes.Length;
        foreach (GameObject cube in attemptCubes) cube.SetActive(true);

        gem.SetActive(false);
        doorOpen = false;
        gameOver = false;
        door.localPosition = doorClosedPos;
    }

    void Update()
    {
        // Smoothly slide the door up/down
        Vector3 target = doorOpen ? doorClosedPos + Vector3.up * doorLift : doorClosedPos;
        door.localPosition = Vector3.Lerp(door.localPosition, target, Time.deltaTime * 4f);

        // Spin the gem when it is shown
        if (gem.activeSelf) gem.transform.Rotate(0f, 90f * Time.deltaTime, 0f);

        if (TryGetTap(out Vector2 screenPos)) HandleTap(screenPos);
    }

    void HandleTap(Vector2 screenPos)
    {
        if (gameOver) return;

        Camera cam = arCamera != null ? arCamera : Camera.main;
        Ray ray = cam.ScreenPointToRay(screenPos);
        if (!Physics.Raycast(ray, out RaycastHit hit)) return;

        Transform tapped = hit.collider.transform;

        // Tapped a dial? Cycle to the next colour.
        for (int i = 0; i < dials.Length; i++)
        {
            if (tapped == dials[i])
            {
                guess[i] = (guess[i] + 1) % palette.Length;
                SetColor(dials[i].GetComponent<Renderer>(), palette[guess[i]]);
                return;
            }
        }

        // Tapped the button? Test the guess.
        if (tapped == submitButton) SubmitGuess();
    }

    void SubmitGuess()
    {
        int slots = guess.Length;
        Color[] result = new Color[slots];
        bool[] secretUsed = new bool[slots];
        bool[] guessUsed = new bool[slots];
        int exact = 0;

        for (int i = 0; i < slots; i++) result[i] = absentColor;

        // Pass 1: right colour, right place
        for (int i = 0; i < slots; i++)
        {
            if (guess[i] == secret[i])
            {
                result[i] = exactColor;
                secretUsed[i] = true;
                guessUsed[i] = true;
                exact++;
            }
        }

        // Pass 2: right colour, wrong place
        for (int i = 0; i < slots; i++)
        {
            if (guessUsed[i]) continue;
            for (int j = 0; j < slots; j++)
            {
                if (!secretUsed[j] && guess[i] == secret[j])
                {
                    result[i] = presentColor;
                    secretUsed[j] = true;
                    guessUsed[i] = true;
                    break;
                }
            }
        }

        for (int i = 0; i < slots; i++) SetColor(feedbackLights[i], result[i]);

        // Win
        if (exact == slots)
        {
            gameOver = true;
            doorOpen = true;
            gem.SetActive(true);
            return;
        }

        // Wrong: remove one attempt cube from the top of the tower
        attemptsLeft--;
        attemptCubes[attemptsLeft].SetActive(false);

        // Lose: reveal the secret code on the dials
        if (attemptsLeft <= 0)
        {
            gameOver = true;
            for (int i = 0; i < slots; i++)
                SetColor(dials[i].GetComponent<Renderer>(), palette[secret[i]]);
        }
    }

    void SetColor(Renderer r, Color c)
    {
        r.material.color = c;
    }

    // Works with the new Input System and the old Input Manager, touch or mouse
    bool TryGetTap(out Vector2 pos)
    {
        pos = default;
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pos = Mouse.current.position.ReadValue();
            return true;
        }
        return false;
#else
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            pos = Input.GetTouch(0).position;
            return true;
        }
        if (Input.GetMouseButtonDown(0))
        {
            pos = Input.mousePosition;
            return true;
        }
        return false;
#endif
    }
}
