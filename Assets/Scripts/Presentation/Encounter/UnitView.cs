using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    public sealed class UnitView : MonoBehaviour
    {
        public Unit Unit { get; private set; }

        MeshRenderer _body;
        TextMesh _label;
        Transform _hpBarFill;
        BoardView _board;

        public void Bind(Unit unit, BoardView board)
        {
            Unit = unit;
            _board = board;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(0.55f, 0.45f, 0.55f);
            body.transform.localPosition = Vector3.up * 0.55f;
            Destroy(body.GetComponent<Collider>());

            _body = body.GetComponent<MeshRenderer>();
            _body.material = new Material(Shader.Find("Universal Render Pipeline/Lit")
                                          ?? Shader.Find("Standard"));
            _body.material.color = ColorFor(unit);

            var hpRoot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hpRoot.name = "HpBarBg";
            hpRoot.transform.SetParent(transform, false);
            hpRoot.transform.localScale = new Vector3(0.7f, 0.08f, 0.08f);
            hpRoot.transform.localPosition = Vector3.up * 1.35f;
            Destroy(hpRoot.GetComponent<Collider>());
            hpRoot.GetComponent<MeshRenderer>().material.color = new Color(0.1f, 0.1f, 0.1f);

            var fillGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fillGo.name = "HpBarFill";
            fillGo.transform.SetParent(hpRoot.transform, false);
            fillGo.transform.localScale = Vector3.one;
            fillGo.transform.localPosition = Vector3.zero;
            Destroy(fillGo.GetComponent<Collider>());
            fillGo.GetComponent<MeshRenderer>().material.color = new Color(0.2f, 0.8f, 0.35f);
            _hpBarFill = fillGo.transform;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = Vector3.up * 1.6f;
            _label = labelGo.AddComponent<TextMesh>();
            _label.characterSize = 0.12f;
            _label.fontSize = 48;
            _label.anchor = TextAnchor.LowerCenter;
            _label.alignment = TextAlignment.Center;
            _label.color = Color.white;
            _label.text = unit.DisplayName;

            SyncTransform();
            SyncStats();
        }

        public void SyncTransform()
        {
            if (Unit == null || _board == null)
                return;
            transform.position = _board.WorldCenterOf(Unit.Position);
        }

        public void SyncStats()
        {
            if (Unit == null)
                return;

            var ratio = Unit.MaxHp <= 0 ? 0f : (float)Unit.Hp / Unit.MaxHp;
            if (_hpBarFill != null)
            {
                _hpBarFill.localScale = new Vector3(Mathf.Clamp01(ratio), 1f, 1f);
                _hpBarFill.localPosition = new Vector3(-(1f - Mathf.Clamp01(ratio)) * 0.5f, 0f, 0f);
            }

            if (_body != null)
                _body.material.color = Unit.IsDowned ? EncounterColors.Downed : ColorFor(Unit);

            if (_label != null)
            {
                _label.text = Unit.IsDowned
                    ? $"{Unit.DisplayName} [Downed]"
                    : $"{Unit.DisplayName}\nAP {Unit.Ap}/{Unit.MaxAp}";
            }

            gameObject.SetActive(!Unit.IsDowned);
        }

        static Color ColorFor(Unit unit)
        {
            if (unit is Hero hero)
            {
                return hero.Role switch
                {
                    HeroRole.Vanguard => EncounterColors.HeroVanguard,
                    HeroRole.Channeler => EncounterColors.HeroChanneler,
                    HeroRole.Warden => EncounterColors.HeroWarden,
                    _ => Color.white
                };
            }

            return EncounterColors.Enemy;
        }

        void LateUpdate()
        {
            if (_label == null || Camera.main == null)
                return;
            _label.transform.rotation = Camera.main.transform.rotation;
        }
    }
}
