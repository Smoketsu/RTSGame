using Rts.Game.Bootstrap;
using Rts.Sim.Units;
using UnityEngine;

namespace Rts.Game.Hud
{
    // One reusable preview per active definition. A missing FBX leaves the footprint and card intact.
    internal sealed class SiteModel
    {
        private string _id;
        private GameObject _view;
        private Material _surface;

        internal void Show(SimulationHost host, UnitDefinition def, Vector3 point, Color tint)
        {
            if (_id != def.Id)
            {
                Hide();
                if (_view != null) Object.Destroy(_view);
                _view = null;
                _id = def.Id;
                GameObject source = host.PlacementModel(_id, out float scale);
                if (source == null) return;
                if (_surface == null) _surface = new Material(Shader.Find("Sprites/Default"));
                _view = Object.Instantiate(source);
                _view.transform.localScale = Vector3.one * (scale * Mathf.Max(1, def.Economy.FootprintTiles));
                foreach (Collider part in _view.GetComponentsInChildren<Collider>(true)) part.enabled = false;
                foreach (Behaviour part in _view.GetComponentsInChildren<Behaviour>(true)) part.enabled = false;
                foreach (Renderer part in _view.GetComponentsInChildren<Renderer>(true))
                {
                    part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    part.receiveShadows = false;
                    Material[] slots = part.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++) slots[i] = _surface;
                    part.sharedMaterials = slots;
                }
            }
            if (_view == null) return;
            tint.a = .32f;
            _surface.color = tint;
            _view.transform.position = point;
            _view.SetActive(true);
        }

        internal void Hide()
        {
            if (_view != null) _view.SetActive(false);
        }

        internal void Dispose()
        {
            if (_view != null) Object.Destroy(_view);
            if (_surface != null) Object.Destroy(_surface);
        }
    }
}
