using UnityEngine;

namespace MUD.Modules.Grids.Samples
{
    /// <summary>
    /// Simple 2D orthographic camera controller for grid demos.
    /// Middle mouse drag pans, mouse wheel zooms, R resets view.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class SimpleGridCameraController : MonoBehaviour
    {
        [Header("Pan")]
        [SerializeField] private bool invertPan = false;

        [Header("Zoom")]
        [SerializeField] private float zoomSpeed = 8f;
        [SerializeField] private float minOrthographicSize = 2f;
        [SerializeField] private float maxOrthographicSize = 30f;

        [Header("Reset")]
        [SerializeField] private KeyCode resetKey = KeyCode.R;

        private Camera targetCamera;
        private Vector3 lastMousePosition;
        private bool dragging;

        private Vector3 initialPosition;
        private float initialOrthographicSize;
        private bool hasInitialState;

        private void Awake()
        {
            targetCamera = GetComponent<Camera>();
            CacheInitialState();
            EnsureOrthographic();
        }

        private void OnEnable()
        {
            if (targetCamera == null)
                targetCamera = GetComponent<Camera>();
            CacheInitialState();
        }

        private void Update()
        {
            if (targetCamera == null)
                return;

            EnsureOrthographic();
            HandlePan();
            HandleZoom();
            HandleReset();
        }

        public void ResetView()
        {
            if (!hasInitialState || targetCamera == null)
                return;

            targetCamera.transform.position = initialPosition;
            targetCamera.orthographicSize = initialOrthographicSize;
        }

        private void CacheInitialState()
        {
            if (hasInitialState || targetCamera == null)
                return;

            initialPosition = targetCamera.transform.position;
            initialOrthographicSize = Mathf.Max(0.01f, targetCamera.orthographicSize);
            hasInitialState = true;
        }

        private void EnsureOrthographic()
        {
            targetCamera.orthographic = true;
            targetCamera.orthographicSize = Mathf.Clamp(
                targetCamera.orthographicSize,
                minOrthographicSize,
                maxOrthographicSize);
        }

        private void HandlePan()
        {
            if (Input.GetMouseButtonDown(2))
            {
                dragging = true;
                lastMousePosition = Input.mousePosition;
            }

            if (Input.GetMouseButtonUp(2))
            {
                dragging = false;
            }

            if (!dragging || !Input.GetMouseButton(2))
                return;

            Vector3 currentMousePosition = Input.mousePosition;
            Vector3 delta = currentMousePosition - lastMousePosition;
            lastMousePosition = currentMousePosition;

            float worldPerPixel = (targetCamera.orthographicSize * 2f) / Mathf.Max(1f, Screen.height);
            Vector3 move = new Vector3(-delta.x * worldPerPixel, -delta.y * worldPerPixel, 0f);
            if (invertPan)
                move = -move;

            targetCamera.transform.position += move;
        }

        private void HandleZoom()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) < 0.0001f)
                return;

            float size = targetCamera.orthographicSize;
            float zoomFactor = 1f - (scroll * zoomSpeed * 0.02f);
            zoomFactor = Mathf.Clamp(zoomFactor, 0.5f, 1.5f);
            size *= zoomFactor;
            targetCamera.orthographicSize = Mathf.Clamp(size, minOrthographicSize, maxOrthographicSize);
        }

        private void HandleReset()
        {
            if (Input.GetKeyDown(resetKey))
                ResetView();
        }
    }
}
