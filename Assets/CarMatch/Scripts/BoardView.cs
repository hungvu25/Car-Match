using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarMatch
{
    // Prototype interaction. LevelData remains unchanged while the scene is running.
    public sealed class BoardView : MonoBehaviour
    {
        [Tooltip("Used when the Levels list is empty. Keeps single-level testing available.")]
        [SerializeField] private LevelData level;
        [Tooltip("Playable levels in order. Add a new asset here to add another level; no code changes needed.")]
        [SerializeField] private LevelData[] levels = System.Array.Empty<LevelData>();
        [SerializeField, Min(0.1f)] private float cellSize = 1f;
        [SerializeField, Min(0.1f)] private float moveSpeed = 5f;

        [SerializeField] private FleetSprites fleetSprites = new FleetSprites();

        [Header("2.5D view")]
        [Tooltip("Tilted perspective camera. Untick to return to the flat orthographic view.")]
        [SerializeField] private bool perspectiveView = true;
        [SerializeField, Range(0f, 60f)] private float tiltAngle = 34f;
        [SerializeField, Range(15f, 70f)] private float fieldOfView = 30f;
        [Tooltip("How far 3D hulls float above the board, in cells. Grid logic is unaffected.")]
        [SerializeField, Range(0f, 1f)] private float hoverHeight = 0.3f;
        [Tooltip("Fill with Car Match > Use Star Sparrow 3D models. Empty slots use Fleet Sprites.")]
        [SerializeField] private FleetModels fleetModels = new FleetModels();
        private Sprite shadowSprite;
        private Texture2D shadowTexture;
        private const string Guide = "Đưa 3 tàu cùng loại vào bãi đáp để chúng hợp nhất và biến mất.";
        private GameObject generatedBoard;
        private StationGeometry stationGeometry;
        private HangarEnvironment hangarView;
        private readonly MobileMapView mobileMap = new MobileMapView();
        private Texture2D whiteTexture;
        private Sprite square;
        private Material spriteMaterial;
        private readonly Dictionary<Vector2Int, Transform> carViews = new Dictionary<Vector2Int, Transform>();
        private readonly Dictionary<Vector2Int, CarColor> carColors = new Dictionary<Vector2Int, CarColor>();
        private readonly HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> hiddenCars = new HashSet<Vector2Int>();
        private readonly List<TunnelState> tunnels = new List<TunnelState>();
        private readonly List<Transform> trayViews = new List<Transform>();
        private TransitTray tray = new TransitTray();
        private readonly CellTraffic traffic = new CellTraffic();
        private readonly Dictionary<int, Transform> roadCars = new Dictionary<int, Transform>();
        private readonly Dictionary<CarDelivery, Transform> deliveryViews = new Dictionary<CarDelivery, Transform>();
        private readonly Dictionary<Transform, Vector3> trayVelocities = new Dictionary<Transform, Vector3>();
        private readonly HashSet<Vector2Int> emergingCells = new HashSet<Vector2Int>();
        // Portrait: the 3D dock is hidden behind the tray bar, so the last leg is drawn by the HUD.
        private sealed class MobileFlight { public CarDelivery delivery; public Sprite icon; public Vector2 from; public float start; }
        private readonly List<MobileFlight> mobileFlights = new List<MobileFlight>();
        private const float MobileFlightTime = .38f;
        private readonly HashSet<Transform> shaking = new HashSet<Transform>();
        private Coroutine arrivalProcessor;
        private int nextTrafficOwner;
        private bool matchingTray;
        private float matchUiStart;
        private bool gameOver;
        private bool won;
        private bool showLevelMenu;
        private readonly List<LevelData> playableLevels = new List<LevelData>();
        private LevelNavigation navigation;
        
        private float HeaderHeight => FleetHud.HeaderPixels;
        private readonly FleetHud hud = new FleetHud();
        [Header("Sound effects")]
        [SerializeField] private GameAudio gameAudio = new GameAudio();
        private int framedWidth;
        private int framedHeight;
        private Rect framedSafeArea;
        private Camera framedCamera;
        private Rect originalCameraRect;
        private string message = "Chọn tàu có đường thông đến lối ra.";
        private GUIStyle markerStyle;
        private float hudInputGuardUntil;
        

        private sealed class EmergingCar
        {
            public Transform view;
            public Vector2Int destination;
            public Vector2Int origin;
        }

        private void Start()
        {
            gameAudio.Initialize(transform);
            foreach (LevelData entry in levels)
            {
                if (entry == null || playableLevels.Contains(entry)) continue;
                playableLevels.Add(entry);
            }
            if (playableLevels.Count == 0 && level != null) playableLevels.Add(level);
            navigation = new LevelNavigation(playableLevels.Count);
            if (navigation.Count > 0) LoadLevel(0);
            else
            {
                message = "Assign Level Data assets to the Levels list on Board.";
                Debug.LogWarning(message, this);
            }
        }

        private void BuildLevel()
        {
            if (level == null)
            {
                Debug.LogWarning("BoardView: assign a Level Data asset before pressing Play.", this);
                return;
            }

            if (level.width < 1 || level.height < 1)
            {
                Debug.LogError("BoardView: board width and height must be positive.", this);
                return;
            }

            whiteTexture = new Texture2D(1, 1);
            whiteTexture.SetPixel(0, 0, Color.white);
            whiteTexture.Apply();
            square = Sprite.Create(whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) spriteMaterial = new Material(shader);

            generatedBoard = new GameObject("Generated Board");
            generatedBoard.transform.SetParent(transform, false);
            stationGeometry = generatedBoard.AddComponent<StationGeometry>();

            foreach (var outside in level.voidCells ?? System.Array.Empty<Vector2Int>()) occupied.Add(outside);
            var hangar = generatedBoard.AddComponent<HangarEnvironment>();
            hangarView = hangar;
            bool decorated = hangar.Available;
            if (decorated) hangar.Build(level, cellSize);

            if (!decorated) for (int y = 0; y < level.height; y++)
            {
                for (int x = 0; x < level.width; x++)
                {
                    if (!IsInside(new Vector2Int(x,y))) continue;
                    DrawRectangle("Cell " + x + "," + y, CellPosition(new Vector2Int(x, y)),
                        Vector2.one * (cellSize * 0.94f), new Color(0.20f, 0.26f, 0.34f), 0);
                }
            }

            foreach (Vector2Int cell in level.exitCells)
            {
                if (!decorated && IsInside(cell)) DrawRectangle("Exit", CellPosition(cell),
                    Vector2.one * (cellSize * 0.9f), new Color(0.20f, 0.55f, 0.43f), 1);
            }

            foreach (Vector2Int cell in level.blockedCells)
            {
                if (!IsInside(cell)) continue;
                occupied.Add(cell);
                if (!decorated) DrawRectangle("Blocked", CellPosition(cell),
                    Vector2.one * (cellSize * 0.9f), new Color(0.08f, 0.10f, 0.14f), 2);
            }

            foreach (TunnelPlacement tunnel in level.tunnels ?? System.Array.Empty<TunnelPlacement>())
            {
                if (!IsInside(tunnel.cell) || !IsInside(tunnel.spawnCell) || occupied.Contains(tunnel.cell) ||
                    Mathf.Abs(tunnel.cell.x - tunnel.spawnCell.x) + Mathf.Abs(tunnel.cell.y - tunnel.spawnCell.y) != 1)
                {
                    Debug.LogError("Invalid or overlapping tunnel at " + tunnel.cell, this);
                    continue;
                }
                occupied.Add(tunnel.cell);
                tunnels.Add(new TunnelState(tunnel));
                Vector2 position = CellPosition(tunnel.cell);
                stationGeometry.Pad(generatedBoard.transform, position, cellSize);
            }

            foreach (CarPlacement car in level.cars)
            {
                if (!IsInside(car.cell) || !occupied.Add(car.cell))
                {
                    Debug.LogError("Invalid or overlapping car at " + car.cell, this);
                    continue;
                }
                CreateCarView(car);
            }
            RefillTunnels(false);
            RevealAccessibleCars();

            if (!decorated) for (int slot = 0; slot < TrayState.Capacity; slot++)
            {
                DrawRectangle("Tray border " + (slot + 1), TrayPosition(slot),
                    new Vector2(0.82f, 1.02f) * cellSize, new Color(0.54f, 0.62f, 0.72f), 0);
                DrawRectangle("Tray slot " + (slot + 1), TrayPosition(slot),
                    new Vector2(0.74f, 0.94f) * cellSize, new Color(0.13f, 0.18f, 0.25f), 1);
            }

            FitCamera();
        }

        private Transform CreateCarView(CarPlacement car)
        {
            Transform root = new GameObject(car.hidden ? "Hatch" : "Ship " + car.color).transform;
            root.SetParent(generatedBoard.transform, false);
            root.localPosition = CellPosition(car.cell);
            carViews.Add(car.cell, root);
            carColors.Add(car.cell, car.color);
            if (car.hidden) hiddenCars.Add(car.cell);
            DrawCarParts(root, car.color, car.hidden);
            return root;
        }

        private void DrawCarParts(Transform root, CarColor color, bool hidden)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject oldPart = root.GetChild(i).gameObject;
                oldPart.SetActive(false);
                Destroy(oldPart);
            }
            if (hidden)
            {
                stationGeometry.Hatch(root, cellSize);
                return;
            }
            if (fleetModels.Has(color))
            {
                DrawShadow(root);
                DrawHull(root, color);   // Last child: LiftHull animates it.
                return;
            }
            DrawIcon(hidden ? "Lid" : "Hull", hidden ? fleetSprites.Lid : fleetSprites.Ship(color),
                root, Vector2.zero, hidden ? .89f : .78f, 4);
        }

        // The root stays on the board plane for path and tray logic; only the hull is lifted.
        private void DrawHull(Transform root, CarColor color)
        {
            Mesh mesh = fleetModels.Hull(color);
            var hull = new GameObject("Hull").transform;
            hull.SetParent(root, false);
            hull.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = hull.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = fleetModels.Material(color);
            renderer.sortingOrder = 4;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Bounds bounds = mesh.bounds;
            float scale = .8f * cellSize / Mathf.Max(.001f, bounds.size.x, bounds.size.z);
            Quaternion rotation = fleetModels.MeshToBoard;
            hull.localRotation = rotation;
            hull.localScale = Vector3.one * scale;
            hull.localPosition = Vector3.back * (hoverHeight * cellSize) - rotation * (bounds.center * scale);
            hull.gameObject.AddComponent<ShipExhaust>().Build(bounds, fleetModels.noseAlongNegativeZ, color);
        }

        private void DrawShadow(Transform root)
        {
            if (shadowSprite == null)
            {
                const int n = 64;
                shadowTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[n * n];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float x = (i % n + .5f) / (n * .5f) - 1, y = (i / n + .5f) / (n * .5f) - 1;
                    float a = Mathf.SmoothStep(1, 0, Mathf.Sqrt(x * x + y * y));
                    pixels[i] = new Color32(0, 0, 0, (byte)(a * a * 255));
                }
                shadowTexture.SetPixels32(pixels);
                shadowTexture.Apply(false, true);
                shadowSprite = Sprite.Create(shadowTexture, new Rect(0, 0, n, n), Vector2.one * .5f, n);
            }
            var shadow = new GameObject("Shadow").transform;
            shadow.SetParent(root, false);
            var renderer = shadow.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = shadowSprite;
            renderer.color = new Color(1, 1, 1, .55f);
            renderer.sortingOrder = 3;
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
            shadow.localScale = new Vector3(.72f, .86f, 1) * cellSize;
            shadow.localPosition = Vector3.zero;
        }

        private Transform DrawIcon(string label, Sprite sprite, Transform parent, Vector2 position, float size, int order)
        {
            var part = new GameObject(label).transform;
            part.SetParent(parent, false);
            var renderer = part.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
            var bounds = sprite.bounds;
            float scale = size * cellSize / Mathf.Max(.001f, bounds.size.x, bounds.size.y);
            part.localScale = Vector3.one * scale;
            part.localPosition = (Vector3)position - bounds.center * scale;
            return part;
        }

        // Animate only the child so even an immediate tap can move the root.
        private IEnumerator LiftHull(Transform hull)
        {
            Vector3 scale = hull.localScale;
            Vector3 center = hull.localPosition;
            for (float time = 0; time < .18f; time += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, time / .18f);
                hull.localScale = scale * Mathf.Lerp(.42f, 1, t);
                hull.localPosition = center + Vector3.down * ((1-t) * cellSize * .14f);
                yield return null;
            }
            hull.localScale = scale;
            hull.localPosition = center;
        }

        private List<EmergingCar> RefillTunnels(bool animate)
        {
            var emerging = new List<EmergingCar>();
            foreach (TunnelState tunnel in tunnels)
            {
                if (!tunnel.TrySpawn(occupied, out CarPlacement car)) continue;
                Transform view = CreateCarView(car);
                if (animate)
                {
                    view.localPosition = CellPosition(tunnel.Cell);
                    view.localScale = Vector3.one * .45f;
                }
                emerging.Add(new EmergingCar { view = view, destination = car.cell, origin = tunnel.Cell });
            }
            return emerging;
        }

        private void RevealAccessibleCars()
        {
            var revealed = new List<Vector2Int>();
            foreach (Vector2Int cell in hiddenCars)
            {
                if (BoardPathfinder.FindPath(level.width, level.height, cell, occupied, level.exitCells) != null)
                    revealed.Add(cell);
            }
            foreach (Vector2Int cell in revealed)
            {
                hiddenCars.Remove(cell);
                DrawCarParts(carViews[cell], carColors[cell], false);
                Transform ship = carViews[cell];
                ship.name = "Ship " + carColors[cell] + " (revealed)";
                StartCoroutine(LiftHull(ship.GetChild(ship.childCount - 1)));
            }
        }

        private bool HasQueuedCars()
        {
            foreach (TunnelState tunnel in tunnels) if (tunnel.Remaining > 0) return true;
            return false;
        }

        private void FitCamera()
        {
            framedWidth = Screen.width;
            framedHeight = Screen.height;
            framedSafeArea = Screen.safeArea;
            Camera viewCamera = Camera.main;
            if (viewCamera == null) return;
            if (framedCamera != viewCamera)
            {
                if (framedCamera != null) framedCamera.rect = originalCameraRect;
                framedCamera = viewCamera;
                originalCameraRect = viewCamera.rect;
            }
            // Reserve actual screen space for the buttons instead of covering the board.
            float bottomInset = FleetHud.FooterPixels / Mathf.Max(1, Screen.height);
            float viewportHeight = Mathf.Clamp(1f - (HeaderHeight + FleetHud.FooterPixels) / Mathf.Max(1, Screen.height), 0.1f, 1f);
            viewCamera.rect = new Rect(0, bottomInset, 1, viewportHeight);
            viewCamera.backgroundColor = FleetHud.MapBackground;
            viewCamera.clearFlags = CameraClearFlags.SolidColor;
            if(hangarView!=null) hangarView.SetDockVisible(!FleetHud.Portrait);
            foreach(var entry in deliveryViews) if(entry.Key.Arrived) SetDockShipVisible(entry.Value);
            if(generatedBoard!=null)
                foreach(Transform part in generatedBoard.transform)
                    if(part.name.StartsWith("Tray border") || part.name.StartsWith("Tray slot"))
                        part.gameObject.SetActive(!FleetHud.Portrait);
            if(FleetHud.Portrait)
            {
                mobileMap.Configure(viewCamera, transform, level.width, level.height, cellSize);
                return;
            }
            float top = level.height * cellSize * 0.5f + cellSize * 0.7f;
            float bottom = TrayPosition(0).y - cellSize * 0.9f;
            float halfWidth = (Mathf.Max(level.width, 6.8f) * 0.5f + 0.7f) * cellSize;
            if (perspectiveView)
            {
                FitPerspective(viewCamera, top, bottom, halfWidth);
                return;
            }
            float aspect = Screen.width / Mathf.Max(1f, Screen.height * viewportHeight);
            Vector3 center = transform.TransformPoint(new Vector3(0, (top + bottom) * 0.5f, 0));
            viewCamera.orthographic = true;
            viewCamera.transform.SetPositionAndRotation(center - transform.forward * 10f, transform.rotation);
            viewCamera.orthographicSize = Mathf.Max((top - bottom) * 0.5f,
                halfWidth / Mathf.Max(0.01f, aspect));
        }

        // Tilt the camera back over the tray edge, then find the closest distance that keeps
        // the board, the hovering hulls and the tray inside the viewport.
        private void FitPerspective(Camera viewCamera, float top, float bottom, float halfWidth)
        {
            viewCamera.orthographic = false;
            viewCamera.fieldOfView = fieldOfView;
            viewCamera.nearClipPlane = 0.05f;
            viewCamera.farClipPlane = 500f;
            Quaternion rotation = transform.rotation * Quaternion.Euler(-tiltAngle, 0, 0);
            viewCamera.transform.rotation = rotation;
            float lift = (hoverHeight + 0.35f) * cellSize;
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
                corners[i] = transform.TransformPoint(new Vector3((i & 1) == 0 ? -halfWidth : halfWidth,
                    (i & 2) == 0 ? bottom : top, (i & 4) == 0 ? 0 : -lift));

            Vector3 aim = transform.TransformPoint(new Vector3(0, (top + bottom) * 0.5f, 0));
            Vector3 forward = rotation * Vector3.forward;
            const float margin = 0.015f;
            float distance = 10f;
            for (int pass = 0; pass < 3; pass++)
            {
                float near = 0.1f, far = 1000f;
                for (int step = 0; step < 40; step++)
                {
                    float mid = (near + far) * 0.5f;
                    viewCamera.transform.position = aim - forward * mid;
                    if (CornersFit(viewCamera, corners, margin, out _)) far = mid; else near = mid;
                }
                distance = far;
                viewCamera.transform.position = aim - forward * distance;
                CornersFit(viewCamera, corners, margin, out Rect used);
                // Centre the projected content; perspective makes the far edge shrink.
                float frustumHeight = 2f * distance * Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                aim += viewCamera.transform.up * ((used.center.y - 0.5f) * frustumHeight)
                     + viewCamera.transform.right * ((used.center.x - 0.5f) * frustumHeight * viewCamera.aspect);
            }
            viewCamera.transform.position = aim - forward * distance;
        }

        private static bool CornersFit(Camera viewCamera, Vector3[] corners, float margin, out Rect used)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            bool fits = true;
            foreach (Vector3 corner in corners)
            {
                Vector3 p = viewCamera.WorldToViewportPoint(corner);
                if (p.z <= viewCamera.nearClipPlane) fits = false;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
            used = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return fits && minX >= margin && minY >= margin && maxX <= 1 - margin && maxY <= 1 - margin;
        }

        private void Update()
        {
            if (generatedBoard != null && (framedWidth != Screen.width || framedHeight != Screen.height || framedSafeArea != Screen.safeArea)) FitCamera();
            ReflowParkedCars();
            if (level == null || generatedBoard == null || gameOver || showLevelMenu || Time.unscaledTime < hudInputGuardUntil)
            { mobileMap.CancelGesture(); return; }

            Vector2 screenPosition;
            if(FleetHud.Portrait)
            {
                if(!mobileMap.ReadTap(out screenPosition)) return;
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                screenPosition = Mouse.current.position.ReadValue();
            else return;
            if (screenPosition.y >= Screen.height - HeaderHeight || screenPosition.y < FleetHud.FooterPixels) return;

            Camera viewCamera = Camera.main;
            if (viewCamera == null) return;
            Ray pointer = viewCamera.ScreenPointToRay(screenPosition);
            // Lifted hulls are drawn above the grid: try their plane first, then the board itself.
            if (hoverHeight > 0 && PointerCell(pointer, hoverHeight * cellSize, out Vector2Int lifted) &&
                carColors.TryGetValue(lifted, out CarColor liftedColor) && !hiddenCars.Contains(lifted) &&
                fleetModels.Has(liftedColor))
            {
                TrySelectCar(lifted);
                return;
            }
            if (PointerCell(pointer, 0, out Vector2Int cell)) TrySelectCar(cell);
        }

        private bool PointerCell(Ray pointer, float height, out Vector2Int cell)
        {
            cell = default;
            var plane = new Plane(transform.forward, transform.position - transform.forward * height);
            if (!plane.Raycast(pointer, out float distance)) return false;
            Vector3 local = transform.InverseTransformPoint(pointer.GetPoint(distance));
            cell = new Vector2Int(
                Mathf.FloorToInt(local.x / cellSize + level.width * 0.5f),
                Mathf.FloorToInt(local.y / cellSize + level.height * 0.5f));
            return true;
        }

        // Kept separate from pointer coordinates so the same interaction can be smoke-tested in Play mode.
        private bool TrySelectCar(Vector2Int cell)
        {
            if (gameOver || showLevelMenu || generatedBoard == null) return false;
            if (!carViews.TryGetValue(cell, out Transform car) || emergingCells.Contains(cell) || shaking.Contains(car)) return false;

            RevealAccessibleCars();
            List<Vector2Int> path = BoardPathfinder.FindPath(level.width, level.height, cell, occupied, level.exitCells);
            if (path == null)
            {
                message = "Đường đến lối ra đang bị chặn.";
                StartCoroutine(ShowBlocked(car));
                return false;
            }
            if (!tray.TryReserve(carColors[cell], out CarDelivery delivery))
            {
                message = "Bãi đáp đã giữ đủ 7 chỗ. Chờ tàu hợp nhất xong để chọn tiếp.";
                return false;
            }

            gameAudio.Selection();

            // Release the board logically now. Traffic reservations keep the visible convoy spaced.
            carViews.Remove(cell);
            carColors.Remove(cell);
            occupied.Remove(cell);
            hiddenCars.Remove(cell);
            deliveryViews.Add(delivery, car);
            car.name = "In transit " + delivery.Color;
            Vector2Int exit = path[path.Count - 1];
            Vector2Int outside = exit;
            if (exit.y == 0) outside += Vector2Int.down;
            else if (exit.y == level.height - 1) outside += Vector2Int.up;
            else if (exit.x == 0) outside += Vector2Int.left;
            else outside += Vector2Int.right;
            path.Add(outside);
            int owner = RegisterTraffic(car, path);
            StartCoroutine(DriveToTray(delivery, car, path, owner));

            foreach (EmergingCar emerging in RefillTunnels(true))
            {
                emergingCells.Add(emerging.destination);
                StartCoroutine(EmergeFromTunnel(emerging));
            }
            RevealAccessibleCars();
            RefreshTurnMessage();
            if (arrivalProcessor == null) arrivalProcessor = StartCoroutine(ProcessArrivals());
            return true;
        }

        private int RegisterTraffic(Transform car, IReadOnlyList<Vector2Int> path)
        {
            int owner = ++nextTrafficOwner;
            traffic.ReserveRoute(owner, path);
            roadCars.Add(owner, car);
            return owner;
        }

        private bool HasFollowingSpace(int owner, Vector3 candidate)
        {
            float gapSquared = cellSize * cellSize * 0.82f * 0.82f;
            foreach (var other in roadCars)
            {
                if (other.Key >= owner || other.Value == null) continue;
                if ((other.Value.localPosition - candidate).sqrMagnitude < gapSquared) return false;
            }
            return true;
        }

        private IEnumerator TravelRoad(Transform car, IReadOnlyList<Vector2Int> path, int owner, bool landing = false)
        {
            float speed = 0;
            while (!traffic.CanEnter(owner, path[0])) yield return null;
            for (int i = 1; i < path.Count; i++)
            {
                while (!traffic.CanEnter(owner, path[i]))
                {
                    speed = 0;
                    yield return null;
                }
                Vector3 target = CellPosition(path[i]);
                while ((car.localPosition - target).sqrMagnitude > 0.00001f)
                {
                    speed = Mathf.MoveTowards(speed, moveSpeed * cellSize, moveSpeed * cellSize * 9f * Time.deltaTime);
                    Vector3 candidate = Vector3.MoveTowards(car.localPosition, target, speed * Time.deltaTime);
                    if (HasFollowingSpace(owner, candidate))
                    {
                        TurnToward(car, candidate - car.localPosition);
                        car.localPosition = candidate;
                        if (landing)
                        {
                            float progress = 1 - Vector3.Distance(candidate, target) / cellSize;
                            car.localScale = Vector3.one * Mathf.SmoothStep(.45f, 1f, progress);
                        }
                    }
                    else speed = 0;
                    yield return null;
                }
                car.localPosition = target;
                traffic.Release(owner, path[i - 1]);
            }
        }

        private void TurnToward(Transform car, Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.000001f) return;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            car.localRotation = Quaternion.RotateTowards(car.localRotation, Quaternion.Euler(0, 0, angle), 720f * Time.deltaTime);
        }

        private IEnumerator DriveToTray(CarDelivery delivery, Transform car, List<Vector2Int> path, int owner)
        {
            SetExhaust(car, true);
            yield return TravelRoad(car, path, owner);
            if (FleetHud.Portrait)
            {
                yield return FlyToMobileTray(delivery, car, path, owner);
                yield break;
            }
            Vector3 origin = car.localPosition;
            Vector3 outward = (Vector3)(CellPosition(path[path.Count - 1]) - CellPosition(path[path.Count - 2]));
            Vector3 firstControl = origin + outward.normalized * (cellSize * 0.55f);
            float duration = Mathf.Clamp(Vector3.Distance(origin, TrayPosition(tray.SlotOf(delivery))) / (cellSize * moveSpeed * 1.3f), 0.22f, 0.65f);
            float elapsed = 0;
            Vector3 velocity = Vector3.zero;
            bool roadReleased = false;
            while (true)
            {
                int slot = tray.SlotOf(delivery);
                if (slot < 0) yield break;
                Vector3 target = TrayPosition(slot);
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 secondControl = target + Vector3.up * (cellSize * 0.65f);
                float u = 1f - t;
                Vector3 desired = u*u*u*origin + 3f*u*u*t*firstControl + 3f*u*t*t*secondControl + t*t*t*target;
                Vector3 nextVelocity = velocity;
                Vector3 candidate = Vector3.SmoothDamp(car.localPosition, desired, ref nextVelocity, 0.045f, cellSize * moveSpeed * 2f, Time.deltaTime);
                if (HasFollowingSpace(owner, candidate))
                {
                    elapsed += Time.deltaTime;
                    velocity = nextVelocity;
                    if (t < 0.65f) TurnToward(car, candidate - car.localPosition);
                    else car.localRotation = Quaternion.RotateTowards(car.localRotation, Quaternion.identity, 900f * Time.deltaTime);
                    car.localPosition = candidate;
                }
                else velocity = Vector3.zero;
                if (!roadReleased && (car.localPosition - origin).sqrMagnitude > cellSize * cellSize * 0.85f * 0.85f)
                {
                    traffic.Release(owner, path[path.Count - 1]);
                    roadReleased = true;
                }
                if (t >= 1f && (car.localPosition - target).sqrMagnitude < 0.0001f) break;
                yield return null;
            }
            car.localPosition = TrayPosition(tray.SlotOf(delivery));
            car.localRotation = Quaternion.identity;
            traffic.Release(owner, path[path.Count - 1]);
            roadCars.Remove(owner);
            SetExhaust(car, false);
            SetDockShipVisible(car);
            tray.MarkArrived(delivery);
        }

        // Hands the ship from the map to the fixed tray bar: hide the 3D ship where it leaves the map view,
        // then the HUD draws it flying into its slot. Arrival (and so matching) waits for the flight.
        private IEnumerator FlyToMobileTray(CarDelivery delivery, Transform car, List<Vector2Int> path, int owner)
        {
            Camera viewCamera = Camera.main;
            Vector2 from = new Vector2(Screen.width * .5f, Screen.height * .5f);
            if (viewCamera != null)
            {
                Vector3 screen = viewCamera.WorldToScreenPoint(car.position);
                Rect view = viewCamera.pixelRect;
                from = new Vector2(Mathf.Clamp(screen.x, view.xMin, view.xMax), Screen.height - Mathf.Clamp(screen.y, view.yMin, view.yMax));
            }
            traffic.Release(owner, path[path.Count - 1]);
            roadCars.Remove(owner);
            int slot = tray.SlotOf(delivery);
            if (slot >= 0) car.localPosition = TrayPosition(slot);
            car.localRotation = Quaternion.identity;
            SetDockShipVisible(car);
            var flight = new MobileFlight { delivery = delivery, icon = fleetSprites.Ship(delivery.Color), from = from, start = Time.time };
            mobileFlights.Add(flight);
            while (Time.time - flight.start < MobileFlightTime)
            {
                if (tray.SlotOf(delivery) < 0) { mobileFlights.Remove(flight); yield break; }
                yield return null;
            }
            mobileFlights.Remove(flight);
            if (tray.SlotOf(delivery) >= 0) car.localPosition = TrayPosition(tray.SlotOf(delivery));
            SetExhaust(car, false);
            tray.MarkArrived(delivery);
        }

        private IEnumerator EmergeFromTunnel(EmergingCar emerging)
        {
            SetExhaust(emerging.view, true);
            var path = new List<Vector2Int> { emerging.origin, emerging.destination };
            int owner = RegisterTraffic(emerging.view, path);
            yield return TravelRoad(emerging.view, path, owner, true);
            emerging.view.localScale = Vector3.one;
            traffic.Release(owner, emerging.destination);
            roadCars.Remove(owner);
            emergingCells.Remove(emerging.destination);
            emerging.view.localRotation = Quaternion.identity;
            SetExhaust(emerging.view, false);
        }

        private static void SetDockShipVisible(Transform ship)
        {
            foreach(var renderer in ship.GetComponentsInChildren<Renderer>(true))
                renderer.enabled=!FleetHud.Portrait;
        }

        private static void SetExhaust(Transform ship, bool burning)
        {
            var exhaust = ship.GetComponentInChildren<ShipExhaust>();
            if (exhaust != null) exhaust.SetBurning(burning);
        }

        private IEnumerator ShowBlocked(Transform car)
        {
            shaking.Add(car);
            Vector3 origin = car.localPosition;
            for (float elapsed = 0; elapsed < 0.18f; elapsed += Time.deltaTime)
            {
                float fade = 1f - elapsed / 0.18f;
                car.localPosition = origin + Vector3.right * (Mathf.Sin(elapsed * 65f) * cellSize * 0.045f * fade);
                yield return null;
            }
            car.localPosition = origin;
            shaking.Remove(car);
        }

        private IEnumerator ProcessArrivals()
        {
            while (!gameOver && tray.PendingCount > 0)
            {
                if (!tray.TryCommitNext(out CarDelivery delivery, out int[] matches))
                {
                    yield return null;
                    continue;
                }
                trayViews.Add(deliveryViews[delivery]);
                if (matches.Length == 3)
                {
                    matchingTray = true;
                    yield return AnimateMatch(matches);
                    matchingTray = false;
                }
                EvaluateEndOfTurn();
                if (!gameOver) RefreshTurnMessage();
            }
            arrivalProcessor = null;
        }

        private void EvaluateEndOfTurn()
        {
            if (gameOver) return;
            if (tray.IsFull)
            {
                gameOver = true;
                message = "Bãi đáp đã đầy. Bấm Chơi lại để thử lại.";
                gameAudio.Defeat();
            }
            else if (carViews.Count == 0 && !HasQueuedCars() && tray.IsEmpty)
            {
                gameOver = true;
                won = true;
                message = "Bạn thắng! Tất cả tàu đã hợp nhất.";
                gameAudio.Victory();
            }
            else if (carViews.Count == 0 && !HasQueuedCars() && tray.PendingCount == 0 && !tray.MatchPending)
            {
                gameOver = true;
                message = "Không còn tàu để ghép đủ bộ ba. Bấm Chơi lại.";
                gameAudio.Defeat();
            }
        }

        private void RefreshTurnMessage()
        {
            message = matchingTray ? "Đang hợp nhất ba tàu… Bạn có thể chọn tiếp." :
                "Bãi đáp: " + tray.Count + "/7 | Đang về: " + tray.PendingCount + " | Có thể bấm liên tiếp";
        }

        private void ReflowParkedCars()
        {
            foreach (CarDelivery delivery in tray.Slots)
            {
                if (!delivery.Arrived || (matchingTray && delivery.Processed)) continue;
                if (!deliveryViews.TryGetValue(delivery, out Transform car) || car == null) continue;
                if (!trayVelocities.TryGetValue(car, out Vector3 velocity)) velocity = Vector3.zero;
                car.localPosition = Vector3.SmoothDamp(car.localPosition, TrayPosition(tray.SlotOf(delivery)), ref velocity, 0.075f);
                trayVelocities[car] = velocity;
            }
        }

        private Vector2 TrayPosition(int slot)
        {
            return new Vector2((slot - 3) * 0.9f, -level.height * 0.5f - 1.5f) * cellSize;
        }

        private IEnumerator AnimateMatch(int[] matches)
        {
            matchUiStart=Time.time;
            message = "Ba tàu cùng loại đang hợp nhất!";
            var grouped = new List<Transform>();
            for (int i = 0; i < trayViews.Count; i++)
            {
                if (i == matches[0])
                    foreach (int index in matches) grouped.Add(trayViews[index]);
                if (System.Array.IndexOf(matches, i) < 0) grouped.Add(trayViews[i]);
            }

            // Gather beside the first matching car, keeping other colors in their order.
            yield return SlideTray(grouped);
            yield return new WaitForSeconds(0.06f);
            gameAudio.Match();
            for (float elapsed = 0; elapsed < 0.18f; elapsed += Time.deltaTime)
            {
                float t = elapsed / 0.18f;
                float scale = Mathf.Lerp(1f, 0f, t*t);
                foreach (int index in matches) trayViews[index].localScale = Vector3.one * scale;
                yield return null;
            }

            for (int i = matches.Length - 1; i >= 0; i--)
            {
                Destroy(trayViews[matches[i]].gameObject);
                trayViews.RemoveAt(matches[i]);
            }
            foreach (CarDelivery delivery in tray.PendingMatch)
            {
                if (deliveryViews.TryGetValue(delivery, out Transform view)) trayVelocities.Remove(view);
                deliveryViews.Remove(delivery);
            }
            tray.CompleteMatch();
            yield return SlideTray(trayViews);
        }

        private IEnumerator SlideTray(IReadOnlyList<Transform> cars)
        {
            var origins = new Vector3[cars.Count];
            for (int i = 0; i < cars.Count; i++) origins[i] = cars[i].localPosition;
            for (float elapsed = 0; elapsed < 0.16f; elapsed += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0, 1, elapsed / 0.16f);
                for (int i = 0; i < cars.Count; i++)
                    cars[i].localPosition = Vector3.Lerp(origins[i], TrayPosition(i), progress);
                yield return null;
            }
            for (int i = 0; i < cars.Count; i++) cars[i].localPosition = TrayPosition(i);
        }

        private void OnGUI()
        {
            GameFont.Apply();
            if (generatedBoard != null) DrawBoardMarkers();
            int queued = 0;
            foreach (var tunnel in tunnels) queued += tunnel.Remaining;
            int flying = 0;
            foreach (var delivery in tray.Slots) if (!delivery.Arrived) flying++;
            var state = new FleetHud.State {
                levelIndex = navigation == null ? 0 : navigation.CurrentIndex,
                levelCount = playableLevels.Count, title = level == null ? "Hạm đội" : DisplayTitle(level),
                occupied = tray.ReservedCount, pending = flying, boardCount = carViews.Count, queued = queued,
                message = message, menu = showLevelMenu, ended = gameOver, won = won,
                hasNext = navigation != null && navigation.HasNext, merging = matchingTray, soundEnabled = gameAudio.Enabled
            };
            state.zoom = mobileMap.Zoom;
            state.matchAge = Time.time-matchUiStart;
            if(FleetHud.Portrait)
            {
                state.dockIcons = new Sprite[tray.Slots.Count];
                state.dockArrived = new bool[tray.Slots.Count];
                state.dockMatching = new bool[tray.Slots.Count];
                for(int i=0;i<tray.Slots.Count;i++)
                {
                    state.dockIcons[i]=fleetSprites.Ship(tray.Slots[i].Color);
                    state.dockArrived[i]=tray.Slots[i].Arrived;
                    foreach(var match in tray.PendingMatch)
                        if(match==tray.Slots[i]) state.dockMatching[i]=true;
                }
                int flights = mobileFlights.Count;
                state.flyIcons = new Sprite[flights];
                state.flyFrom = new Vector2[flights];
                state.flySlot = new int[flights];
                state.flyProgress = new float[flights];
                for(int i=0;i<flights;i++)
                {
                    MobileFlight flight = mobileFlights[i];
                    state.flyIcons[i] = flight.icon;
                    state.flyFrom[i] = flight.from;
                    state.flySlot[i] = Mathf.Max(0, tray.SlotOf(flight.delivery));
                    state.flyProgress[i] = (Time.time - flight.start) / MobileFlightTime;
                }
            }
            state.names = new string[playableLevels.Count];
            state.descriptions = new string[playableLevels.Count];
            for(int i=0; i<playableLevels.Count; i++)
            {
                LevelData entry = playableLevels[i];
                state.names[i] = DisplayTitle(entry);
                bool pad = entry.tunnels != null && entry.tunnels.Length > 0;
                bool hatch = System.Array.Exists(entry.cars, ship => ship.hidden);
                state.descriptions[i] = pad && hatch ? "Trạm tiếp viện + khoang chứa" : pad ? "Điều phối tàu từ trạm tiếp viện" :
                    hatch ? "Mở đường đến khoang chứa" : "Tìm đường và hợp nhất bộ ba";
            }
            FleetHud.Action hudAction = hud.Draw(state);
            // A HUD button (e.g. picking a level) must not also land on the map below it.
            if (hudAction != FleetHud.Action.None) hudInputGuardUntil = Time.unscaledTime + 0.25f;
            switch(hudAction)
            {
                case FleetHud.Action.Sound: gameAudio.Toggle(); break;
                case FleetHud.Action.Levels: showLevelMenu = true; break;
                case FleetHud.Action.Close: showLevelMenu = false; break;
                case FleetHud.Action.Restart: RestartLevel(); break;
                case FleetHud.Action.Next:
                    if(navigation != null && navigation.TryAdvance(won)) LoadLevel(navigation.CurrentIndex);
                    break;
                case FleetHud.Action.Select: LoadLevel(state.selected); break;
            }
        }

        private void DrawBoardMarkers()
        {
            Camera viewCamera = Camera.main;
            if (viewCamera == null) return;
            if (markerStyle == null)
            {
                markerStyle = new GUIStyle(GUI.skin.label);
                markerStyle.padding = new RectOffset();
                markerStyle.alignment = TextAnchor.MiddleCenter;
                markerStyle.fontStyle = FontStyle.Bold;
                markerStyle.normal.textColor = Color.white;
            }
            foreach (Vector2Int cell in hiddenCars) DrawMarker(viewCamera, cell, "?", 0, .23f);
            foreach (TunnelState tunnel in tunnels) DrawMarker(viewCamera, tunnel.Cell, tunnel.Remaining.ToString(), 0, .18f);
        }

        private void DrawMarker(Camera viewCamera, Vector2Int cell, string label, float offset, float height = 0)
        {
            Vector2 local = CellPosition(cell) + Vector2.up * (cellSize * offset);
            Vector3 screen = viewCamera.WorldToScreenPoint(transform.TransformPoint((Vector3)local + Vector3.back * (height * cellSize)));
            Vector3 edge = viewCamera.WorldToScreenPoint(transform.TransformPoint((Vector3)(local + Vector2.right * cellSize) + Vector3.back * (height * cellSize)));
            float size = Mathf.Abs(edge.x - screen.x);
            markerStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(size * 0.4f), 9, 36);
            if (screen.z > 0 && viewCamera.pixelRect.Contains(new Vector2(screen.x,screen.y)))
                GUI.Label(new Rect(screen.x - size * 0.5f, Screen.height - screen.y - size * 0.5f, size, size), label, markerStyle);
        }

        private void RestartLevel()
        {
            if (navigation != null) LoadLevel(navigation.CurrentIndex);
        }

        private void LoadLevel(int index)
        {
            if (navigation == null || !navigation.TrySelect(index)) return;

            mobileMap.Reset();
            gameAudio.Stop();
            gameAudio.ClearCounters();
            StopAllCoroutines();
            ReleaseGraphics();
            carViews.Clear();
            carColors.Clear();
            occupied.Clear();
            hiddenCars.Clear();
            tunnels.Clear();
            trayViews.Clear();
            tray = new TransitTray();
            traffic.Clear();
            roadCars.Clear();
            deliveryViews.Clear();
            trayVelocities.Clear();
            emergingCells.Clear();
            mobileFlights.Clear();
            shaking.Clear();
            arrivalProcessor = null;
            nextTrafficOwner = 0;
            matchingTray = false;
            gameOver = false;
            won = false;
            showLevelMenu = false;
            level = playableLevels[index];
            message = Guide;
            if (level.tunnels != null && level.tunnels.Length > 0) message += " Số trên trạm tiếp viện là số tàu còn chờ tiếp viện.";
            else if (System.Array.Exists(level.cars, c => c.hidden)) message += " Khoang ? mở khi có đường ra.";
            else if (level.blockedCells != null && level.blockedCells.Length > 0) message += " Tàu bị chắn chưa bay được: đưa tàu phía trước đi trước.";
            BuildLevel();
        }

        private bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < level.width && cell.y >= 0 && cell.y < level.height &&
                System.Array.IndexOf(level.voidCells ?? System.Array.Empty<Vector2Int>(), cell) < 0;
        }

        private Vector2 CellPosition(Vector2Int cell)
        {
            return new Vector2(cell.x - (level.width - 1) * 0.5f,
                cell.y - (level.height - 1) * 0.5f) * cellSize;
        }

        private void DrawRectangle(string label, Vector2 position, Vector2 size, Color tint, int order, Transform parent = null)
        {
            GameObject part = new GameObject(label);
            part.transform.SetParent(parent != null ? parent : generatedBoard.transform, false);
            part.transform.localPosition = new Vector3(position.x, position.y, 0);
            part.transform.localScale = new Vector3(size.x, size.y, 1);
            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = tint;
            renderer.sortingOrder = order;
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
        }

        // Legacy display strings mention cars. Preserve the original level assets.
        private static string DisplayTitle(LevelData data)
        {
            switch (data.name)
            {
                case "Level01": return "Khởi hành";
                case "Level02": return "Tàu chắn đường";
                case "Level03_Tunnel": return "Trạm tiếp viện";
                case "Level04_Mystery": return "Khoang chứa";
                case "Level05_Combined": return "Trạm tiếp viện và khoang chứa";
                default: return data.title;
            }
        }

        private void OnDestroy()
        {
            gameAudio.Stop();
            hud.Dispose();
            fleetSprites.Release();
            fleetModels.Release();
            if (shadowSprite != null) Destroy(shadowSprite);
            if (shadowTexture != null) Destroy(shadowTexture);
            ReleaseGraphics();
            if (framedCamera != null) framedCamera.rect = originalCameraRect;
        }

        private void ReleaseGraphics()
        {
            if (generatedBoard != null)
            {
                // Hide immediately; Destroy completes at the end of the frame.
                generatedBoard.SetActive(false);
                Destroy(generatedBoard);
            }
            if (spriteMaterial != null) Destroy(spriteMaterial);
            if (square != null) Destroy(square);
            if (whiteTexture != null) Destroy(whiteTexture);
            generatedBoard = null;
            spriteMaterial = null;
            square = null;
            whiteTexture = null;
        }
    }
}


