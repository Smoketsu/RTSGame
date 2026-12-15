// The compact and expanded maps share one pointer surface and the existing order path.
// The team-visible chart is rebuilt on a tick or perspective change. Selection, rallies,
// alerts and camera position update between simulation steps.
using Rts.Game.Controls;
using Rts.Game.Bootstrap;
using Rts.Game.CameraRig;
using Rts.Game.Presentation;
using Rts.Game.TerrainDisplay;
using Rts.Game.UnitSelection;
using Rts.Sim;
using Rts.Sim.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Terrain, fog, units, Core and camera frame in one small texture, with camera and order input.</summary>
    [DisallowMultipleComponent]
    public sealed class Minimap : MonoBehaviour
    {
        /// <summary>Receives pointer events on the minimap image only (a handler on the HUD root would also catch every other panel).</summary>
        private sealed class Pointer : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            /// <summary>The minimap that acts on the events. Range: set right after AddComponent.</summary>
            public Minimap Owner;

            /// <summary>Forwards a press.</summary>
            /// <param name="eventData">The pointer event.</param>
            public void OnPointerDown(PointerEventData eventData)
            {
                Owner.OnPress(eventData, false);
            }

            /// <summary>Forwards a drag (only the left button moves the camera while dragging).</summary>
            /// <param name="eventData">The pointer event.</param>
            public void OnDrag(PointerEventData eventData)
            {
                Owner.OnPress(eventData, true);
            }
        }

        /// <summary>Edge of the minimap's longer side. Unit: reference pixels (1920 x 1080). Range: 128 to 256; default 256.</summary>
        [SerializeField, Range(128f, 256f)] private float size = 256f;

        /// <summary>Brightness of explored tiles the team does not see now. Unit: fraction. Range: 0 to 1; default 0.45.</summary>
        [SerializeField, Range(0f, 1f)] private float exploredBrightness = 0.45f;

        /// <summary>Colour of the camera frame. Unit: RGBA, each channel 0 to 1.</summary>
        private static readonly Color32 FrameColor = new Color32(255, 255, 255, 255);

        private readonly Vector2[] _corners = new Vector2[4];
        private static readonly Vector3[] Viewport = { new Vector3(0,0,0), new Vector3(1,0,0), new Vector3(1,1,0), new Vector3(0,1,0) };
        private MapPanel _panel;
        private GameMenu _menu;
        private StrategicMap _small, _large, _chart;
        private int _lastTick = -1;
        private bool _playback;
        private RawImage _image;
        private Image _trim;
        private CommandRail _rail;
        private PlayerId _lastViewer = PlayerId.None;
        private Simulation _match;
        private MessageLine _messages;
        private readonly RallyTargets _rallies = new RallyTargets();

        /// <summary>The local command path. Range: null until found.</summary>
        private LocalCommands _commands;

        /// <summary>The terrain view used to check map readiness. Range: null until found.</summary>
        private TerrainView _terrain;

        /// <summary>The selection, for orders and ground points. Range: null until found.</summary>
        private SelectionController _selection;

        /// <summary>The camera controller, for moving the view. Range: null until found.</summary>
        private RtsCameraController _cameraController;

        /// <summary>Builds the image, bottom left, with its pointer receiver; hidden until a match runs.</summary>
        private void Awake()
        {
            _panel = new MapPanel(transform);
            _image = HudBuild.Rect(transform, "Minimap", new Vector2(0f, 0f), new Vector2(32f, 32f), new Vector2(size, size)).gameObject.AddComponent<RawImage>();
            _image.color = Color.white;
            _image.raycastTarget = true;
            _rail = new CommandRail(transform);
            // The frame is behind the map and never alters the raycast rectangle.
            _trim = HudSkin.Trim(transform, 0, 65);
            _trim.rectTransform.anchorMin = _trim.rectTransform.anchorMax = _trim.rectTransform.pivot = Vector2.zero;
            _trim.rectTransform.anchoredPosition = new Vector2(7, 7);
            _trim.gameObject.SetActive(false);
            _image.gameObject.AddComponent<Pointer>().Owner = this;
            _image.gameObject.SetActive(false);
        }

        private void OnDestroy() => ReleaseMaps();

        private void ReleaseMaps()
        {
            if (_small != null) Destroy(_small.Texture);
            if (_large != null) Destroy(_large.Texture);
            _chart = _small = _large = null;
        }

        private void LateUpdate()
        {
            if (_commands == null) _commands = FindAnyObjectByType<LocalCommands>();
            if (_terrain == null) _terrain = FindAnyObjectByType<TerrainView>();
            bool ready = _commands != null && _commands.IsReady && _terrain != null && _terrain.HasTerrain;
            _image.gameObject.SetActive(ready);
            _rail.Visible(ready);
            if (!ready)
            {
                _trim.gameObject.SetActive(false);
                _panel.Reset();
                _panel.Visible(false,329);
                _lastTick = -1;
                _small?.Invalidate();
                _large?.Invalidate();
                return;
            }
            Simulation sim = _commands.Host.Match;
            bool playback = _commands.Host.IsPlayback;
            if (_match != sim || _lastViewer != _commands.LocalPlayer || sim.Clock.Tick < _lastTick || playback != _playback)
            {
                if (_match != sim) ReleaseMaps();
                _match = sim;
                _lastViewer = _commands.LocalPlayer;
                _playback = playback;
                _panel.Reset();
                HudSkin.Paint(_trim,HudSkin.Faction(sim,_lastViewer));
                _small?.Invalidate();
                _large?.Invalidate();
            }
            _lastTick = sim.Clock.Tick;
            if (_selection == null) _selection = FindAnyObjectByType<SelectionController>();
            if (_menu == null) _menu = GetComponent<GameMenu>();
            bool available = !PointerCapture.IsCaptured && (_menu == null || !_menu.BlocksCameraJump);
            if (!available && _panel.Open) _panel.Toggle();
            if (available && GameInput.GetKeyDown(KeyCode.M) && !GameInput.GetMouseButton(0) &&
                !GameInput.GetMouseButton(1)) _panel.Toggle();
            bool open = _panel.Open;
            int w = sim.Terrain.Width, h = sim.Terrain.Height;
            if (open && _large == null) _large = new StrategicMap(w,h,true);
            if (!open && _small == null) _small = new StrategicMap(w,h,false);
            StrategicMap chart = open ? _large : _small;
            float scale = Mathf.Min(size,256f)/Mathf.Max(w,h);
            float left = w*scale + 73;
            if (_chart != chart)
            {
                _chart = chart;
                _chart.Invalidate();
                _image.texture = chart.Texture;
                RectTransform rt = _image.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = open ? Vector2.one*.5f : Vector2.zero;
                rt.anchoredPosition = open ? new Vector2(-200,55) : new Vector2(32,32);
                rt.sizeDelta = new Vector2(w,h)*(open ? 528f/Mathf.Max(w,h) : scale);
                _trim.rectTransform.sizeDelta = new Vector2(w*scale+50,h*scale+50);
            }
            _trim.gameObject.SetActive(!open);
            _panel.Visible(available,left);
            _rail.Refresh(_commands,left);
            chart.Draw(sim,_lastViewer,open ? _panel.Layer : MapLayer.Forces,exploredBrightness,playback ? null : _selection);
            DrawCameraFrame(w,h);
            if (!playback) DrawLocations(sim,w,h);
            if (open) _panel.Refresh(sim,chart,HudSkin.Faction(sim,_lastViewer),HoverTile(w,h));
            chart.Texture.SetPixels32(chart.Pixels);
            chart.Texture.Apply(false);
        }

        private int HoverTile(int w, int h)
        {
            RectTransform rt = _image.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,GameInput.mousePosition,null,out Vector2 p)) return -1;
            Rect r = rt.rect;
            int x = Mathf.FloorToInt((p.x-r.xMin)*w/r.width);
            int y = Mathf.FloorToInt((p.y-r.yMin)*h/r.height);
            return x < 0 || y < 0 || x >= w || y >= h ? -1 : y*w+x;
        }

        private void DrawLocations(Simulation sim, int width, int height)
        {
            _rallies.Collect(sim,_lastViewer,_selection);
            int scale = _panel.Open ? 3 : 2;
            for (int i = 0; i < _rallies.Count; i++)
            {
                int tile = sim.Terrain.TileOf(_rallies.Points[i]);
                int x = _chart.Mid(tile%width), y = _chart.Mid(tile/width);
                int dx = x+6*scale < _chart.Width ? 1 : -1, dy = y+7*scale < _chart.Height ? 1 : -1;
                for (int j = 0; j <= 6*scale; j++)
                    _chart.Rect(x,y+j*dy,scale,1,MenuArt.Light);
                for (int j = 1; j <= 5*scale; j++)
                    for (int k = 3*scale; k <= 6*scale; k++) _chart.Dot(x+j*dx,y+k*dy,MenuArt.Mint);
            }
            if (_messages == null) _messages = GetComponent<MessageLine>();
            BattleWatch watch = _messages?.Watch;
            if (watch == null || !watch.Current(_commands)) return;
            for (int i = 0; i < BattleWatch.Limit; i++)
            {
                if (!watch.Read(i,out BattleWatch.Site site)) continue;
                int x = _chart.Mid(Mathf.Clamp((int)site.Point.x,0,width-1));
                int y = _chart.Mid(Mathf.Clamp((int)site.Point.y,0,height-1));
                int radius = scale*(HudFeedback.Reduced ? 7 : 6+(sim.Clock.Tick%sim.Clock.TicksPerSecond)*3/sim.Clock.TicksPerSecond);
                for (int j = -radius; j <= radius; j++)
                {
                    int d = radius-Mathf.Abs(j);
                    _chart.Rect(x+j,y+d,2,2,site.Tint);
                    _chart.Rect(x+j,y-d,2,2,site.Tint);
                }
                int cx = Mathf.Clamp(x,2*scale,_chart.Width-3*scale), cy = Mathf.Clamp(y,3*scale,_chart.Height-4*scale);
                for (int j = -2; j <= 2; j++)
                    for (int k = -3; k <= 3; k++)
                        _chart.Rect(cx+j*scale,cy+k*scale,scale,scale,BattleWatch.Ink(i,j,k) ? MenuArt.Light : MenuArt.Ink);
            }
        }

        private void DrawCameraFrame(int width, int height)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                Ray ray = camera.ViewportPointToRay(Viewport[i]);
                // A ray that never reaches the ground (above the horizon) is clamped to a far point along the ground direction.
                float t = ray.direction.y < -1e-4f ? -ray.origin.y / ray.direction.y : 200f;
                Vector3 hit = ray.GetPoint(t);
                _corners[i] = new Vector2(hit.x, hit.z);
            }
            for (int i = 0; i < 4; i++)
            {
                Line(_corners[i], _corners[(i + 1) % 4], width, height);
            }
        }

        /// <summary>Draws a line between two points in tiles (Bresenham on pixels, clipped to the texture).</summary>
        /// <param name="from">Start point. Unit: tiles.</param>
        /// <param name="to">End point. Unit: tiles.</param>
        /// <param name="width">Map width. Unit: tiles.</param>
        /// <param name="height">Map height. Unit: tiles.</param>
        private void Line(Vector2 from, Vector2 to, int width, int height)
        {
            int x0 = Mathf.FloorToInt(from.x*_chart.Cell);
            int y0 = Mathf.FloorToInt(from.y*_chart.Cell);
            int x1 = Mathf.FloorToInt(to.x*_chart.Cell);
            int y1 = Mathf.FloorToInt(to.y*_chart.Cell);
            int dx = Mathf.Abs(x1 - x0);
            int dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            // Step limit, so a far-off corner cannot make the loop long. Unit: pixels.
            int limit = 4 * (_chart.Width + _chart.Height);
            for (int step = 0; step < limit; step++)
            {
                _chart.Rect(x0,y0,2,2,FrameColor);
                if (x0 == x1 && y0 == y1)
                {
                    break;
                }
                int e2 = 2 * err;
                if (e2 >= dy)
                {
                    err += dy;
                    x0 += sx;
                }
                if (e2 <= dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        private void OnPress(PointerEventData eventData, bool drag)
        {
            if (_commands == null || !_commands.IsReady || PointerCapture.IsCaptured || (_menu != null && _menu.BlocksCameraJump))
            {
                return;
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_image.rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                return;
            }
            Rect rect = _image.rectTransform.rect;
            // Position across the minimap. Unit: fraction. Range: 0 to 1 (clamped).
            float u = Mathf.Clamp01((local.x - rect.xMin) / rect.width);
            float v = Mathf.Clamp01((local.y - rect.yMin) / rect.height);
            Simulation sim = _commands.Host.Match;
            // The point in tiles; it becomes a command only through ToSimPoint's integer cells.
            float x = u * sim.Terrain.Width;
            float y = v * sim.Terrain.Height;
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            if (_cameraController == null)
            {
                _cameraController = FindAnyObjectByType<RtsCameraController>();
            }
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                if (!drag && !_commands.Host.IsPlayback && _selection != null && _selection.AttackMoveArmed)
                {
                    _selection.IssueAttackMoveAt(_selection.ToSimPoint(new Vector3(x, 0f, y)));
                }
                else if (_cameraController != null)
                {
                    _cameraController.CentreOn(x, y);
                }
            }
            else if (eventData.button == PointerEventData.InputButton.Right && !drag && !_commands.Host.IsPlayback && _selection != null)
            {
                _selection.IssueGroundOrder(_selection.ToSimPoint(new Vector3(x, 0f, y)));
            }
        }
    }
}
