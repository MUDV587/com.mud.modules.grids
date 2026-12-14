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
        [SerializeField] private Camera targetCamera;
        [SerializeField] private bool invertPan = false;
        [SerializeField] private float zoomSpeed = 8f;
        [SerializeField] private float minOrthographicSize = 2f;
        [SerializeField] private float maxOrthographicSize = 30f;
        [SerializeField] private KeyCode resetKey = KeyCode.R;

        private Vector3 lastMousePosition;
        private bool dragging;
        private Vector3 initialPosition;
        private float initialOrthographicSize;

        private void Awake()
        {
            if (targetCamera == null)
                return;

            targetCamera.orthographicSize = Mathf.Clamp(targetCamera.orthographicSize, minOrthographicSize, maxOrthographicSize);
            initialPosition = targetCamera.transform.position;
            initialOrthographicSize = targetCamera.orthographicSize;
        }

        private void Update()
        {
            if (targetCamera == null)
                return;

            HandlePan();
            HandleZoom();
            HandleReset();
        }

        public void ResetView()
        {
            if (targetCamera == null)
                return;

            targetCamera.transform.position = initialPosition;
            targetCamera.orthographicSize = initialOrthographicSize;
        }

        /// <summary>Sets the view that <see cref="ResetView"/> restores.</summary>
        public void SetHome(Vector3 position, float size)
        {
            initialPosition = position;
            initialOrthographicSize = Mathf.Clamp(size, minOrthographicSize, maxOrthographicSize);
        }

        private void HandlePan()
        {
            if (Input.GetMouseButtonDown(2))
            {
                dragging = true;
                lastMousePosition = Input.mousePosition;
            }

            if (Input.GetMouseButtonUp(2))
                dragging = false;

            if (!dragging)
                return;

            Vector3 currentMousePosition = Input.mousePosition;
            if (!float.IsFinite(currentMousePosition.x) || !float.IsFinite(currentMousePosition.y)
                || !float.IsFinite(lastMousePosition.x) || !float.IsFinite(lastMousePosition.y))
            {
                // No real mouse (headless / unfocused editor): skip until a finite position arrives.
                lastMousePosition = currentMousePosition;
                return;
            }
            Vector3 worldBefore = targetCamera.ScreenToWorldPoint(lastMousePosition);
            Vector3 worldAfter = targetCamera.ScreenToWorldPoint(currentMousePosition);
            Vector3 delta = worldAfter - worldBefore;
            targetCamera.transform.position += invertPan ? delta : -delta;
            lastMousePosition = currentMousePosition;
        }

        private void HandleZoom()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) <= 0.001f)
                return;

            float factor = 1f - (scroll * zoomSpeed * 0.02f);
            float size = Mathf.Clamp(targetCamera.orthographicSize * Mathf.Clamp(factor, 0.5f, 1.5f), minOrthographicSize, maxOrthographicSize);
            targetCamera.orthographicSize = size;
        }

        private void HandleReset()
        {
            if (Input.GetKeyDown(resetKey))
                ResetView();
        }
    }
}
