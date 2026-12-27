using System.Collections.Generic;
using IronReliquary.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace IronReliquary.Gameplay
{
    public sealed class ProjectileEntity : MonoBehaviour
    {
        private MechUnitController _owner;
        private WeaponDefinition _weapon;
        private float _redlineMultiplier;
        private Vector3 _velocity;
        private Vector3 _targetPoint;
        private MechUnitController _homingTarget;
        private bool _isMissile;
        private float _age;
        private float _maxLifetime;
        private bool _active;
        private Renderer _renderer;

        private static readonly Collider[] OverlapBuffer = new Collider[24];

        public void InitVisual()
        {
            _renderer = GetComponent<Renderer>();
        }

        public void Launch(
            MechUnitController owner,
            WeaponDefinition weapon,
            float redlineMultiplier,
            Vector3 origin,
            Vector3 direction,
            Vector3 targetPoint,
            MechUnitController homingTarget,
            Color color,
            float scale,
            bool isMissile)
        {
            _owner = owner;
            _weapon = weapon;
            _redlineMultiplier = redlineMultiplier;
            _isMissile = isMissile;
            _targetPoint = targetPoint;
            _homingTarget = homingTarget;
            _age = 0f;
            _maxLifetime = isMissile ? 4.2f : Mathf.Clamp(weapon.Range / Mathf.Max(20f, weapon.ProjectileSpeed) + 0.35f, 0.5f, 3.0f);
            _active = true;

            transform.position = origin;
            if (isMissile)
            {
                // Launch steeply upward out of carapace pod before arcing toward target
                Vector3 arcDir = (direction * 0.45f + Vector3.up * 0.85f).normalized;
                _velocity = arcDir * (weapon.ProjectileSpeed * 0.72f);
                transform.localScale = new Vector3(scale * 0.45f, scale * 0.45f, scale * 1.9f);
            }
            else
            {
                _velocity = direction.normalized * weapon.ProjectileSpeed;
                transform.localScale = new Vector3(scale, scale, scale * (weapon.FireMode == WeaponFireMode.RapidKinetic ? 3.2f : 1.4f));
            }

            if (_velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(_velocity.normalized);

            if (_renderer != null)
            {
                _renderer.sharedMaterial = MaterialFactory.GetEmissive(
                    $"Proj_{weapon.Id}_{(int)(color.r * 10)}_{(int)(color.g * 10)}_{(int)(color.b * 10)}",
                    color,
                    3.2f);
            }

            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_active)
                return;

            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _maxLifetime)
            {
                ReleaseSelf();
                return;
            }

            if (_isMissile && _age > 0.22f)
            {
                Vector3 desiredPoint = (_homingTarget != null && _homingTarget.IsAlive)
                    ? _homingTarget.CenterMassPosition
                    : _targetPoint;
                Vector3 toTarget = (desiredPoint - transform.position).normalized;
                float turnRate = _age < 0.75f ? 3.8f : 6.2f;
                Vector3 newDir = Vector3.RotateTowards(_velocity.normalized, toTarget, turnRate * dt, 0f);
                float speed = Mathf.Lerp(_velocity.magnitude, _weapon.ProjectileSpeed, dt * 3.5f);
                _velocity = newDir * speed;
            }

            Vector3 step = _velocity * dt;
            float dist = step.magnitude;
            if (dist > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(step / dist);

                if (Physics.Raycast(transform.position, step / dist, out RaycastHit hit, dist + 0.35f, ~0, QueryTriggerInteraction.Ignore))
                {
                    MechUnitController hitMech = hit.collider.GetComponentInParent<MechUnitController>();
                    if (hitMech == null || hitMech != _owner)
                    {
                        OnImpact(hit.point, hitMech);
                        return;
                    }
                }
            }

            transform.position += step;
        }

        private void OnImpact(Vector3 impactPoint, MechUnitController directHitMech)
        {
            if (_weapon.SplashRadius > 0.5f)
            {
                int count = Physics.OverlapSphereNonAlloc(impactPoint, _weapon.SplashRadius, OverlapBuffer, ~0, QueryTriggerInteraction.Ignore);
                HashSet<MechUnitController> damaged = new HashSet<MechUnitController>();
                for (int i = 0; i < count; i++)
                {
                    MechUnitController mech = OverlapBuffer[i].GetComponentInParent<MechUnitController>();
                    if (mech == null || !mech.IsAlive || mech == _owner || !damaged.Add(mech))
                        continue;

                    if (_owner != null && mech.Team == _owner.Team)
                        continue;

                    float dist = Vector3.Distance(impactPoint, mech.CenterMassPosition);
                    float falloff = Mathf.Clamp(1f - (dist / (_weapon.SplashRadius * 1.25f)), 0.35f, 1f);
                    mech.ReceiveHit(_owner, _weapon, _redlineMultiplier * falloff, impactPoint);
                }

                Color blastColor = _weapon.FireMode == WeaponFireMode.ChargedPlasma
                    ? new Color(1.0f, 0.55f, 0.12f, 0.55f)
                    : new Color(1.0f, 0.36f, 0.12f, 0.48f);
                CombatEffectsPool.Instance?.SpawnShockwave(impactPoint, _weapon.SplashRadius * 1.45f, 0.32f, blastColor);
                ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.Explosion, impactPoint, 0.35f, 1.35f);
            }
            else if (directHitMech != null && directHitMech.IsAlive && (_owner == null || directHitMech.Team != _owner.Team))
            {
                directHitMech.ReceiveHit(_owner, _weapon, _redlineMultiplier, impactPoint);
                CombatEffectsPool.Instance?.SpawnShockwave(impactPoint, 2.8f, 0.14f, new Color(1.0f, 0.85f, 0.45f, 0.55f));
            }
            else
            {
                CombatEffectsPool.Instance?.SpawnShockwave(impactPoint, 2.2f, 0.14f, new Color(0.85f, 0.82f, 0.72f, 0.42f));
            }

            ReleaseSelf();
        }

        private void ReleaseSelf()
        {
            if (!_active) return;
            _active = false;
            CombatEffectsPool.Instance?.ReleaseProjectile(this);
        }
    }

    public sealed class BeamFlashEffect : MonoBehaviour
    {
        private float _age;
        private float _duration;
        private Vector3 _baseScale;
        private bool _active;
        private Material _mat;
        private Color _baseColor;

        public void InitVisual()
        {
            _mat = MaterialFactory.CreateTransparentInstance("BeamFlashMat", new Color(1f, 0.5f, 0.1f, 0.9f), 3.4f);
            GetComponent<Renderer>().sharedMaterial = _mat;
        }

        public void Show(Vector3 start, Vector3 end, float width, float duration, Color color)
        {
            Vector3 diff = end - start;
            float len = Mathf.Max(0.5f, diff.magnitude);
            transform.position = start + diff * 0.5f;
            transform.rotation = Quaternion.LookRotation(diff / len);
            _baseScale = new Vector3(width, width, len);
            transform.localScale = _baseScale;
            _baseColor = color;
            _duration = Mathf.Max(0.05f, duration);
            _age = 0f;
            _active = true;
            MaterialFactory.SetMaterialColorAndEmission(_mat, color, new Color(color.r, color.g, color.b, 1f) * 3.5f);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_active) return;
            _age += Time.deltaTime;
            float t = _age / _duration;
            if (t >= 1f)
            {
                _active = false;
                CombatEffectsPool.Instance?.ReleaseBeam(this);
                return;
            }

            float shrink = 1f - t;
            transform.localScale = new Vector3(_baseScale.x * shrink, _baseScale.y * shrink, _baseScale.z);
            Color c = new Color(_baseColor.r, _baseColor.g, _baseColor.b, _baseColor.a * shrink);
            MaterialFactory.SetMaterialColorAndEmission(_mat, c, new Color(c.r, c.g, c.b, 1f) * (3.2f * shrink));
        }
    }

    public sealed class ShockwaveEffect : MonoBehaviour
    {
        private float _age;
        private float _duration;
        private float _maxDiameter;
        private Color _color;
        private Material _mat;
        private bool _active;

        public void InitVisual()
        {
            _mat = MaterialFactory.CreateTransparentInstance("ShockwaveMat", new Color(1f, 0.6f, 0.2f, 0.5f), 2.4f);
            GetComponent<Renderer>().sharedMaterial = _mat;
        }

        public void Play(Vector3 pos, float maxDiameter, float duration, Color color)
        {
            transform.position = pos;
            transform.localScale = Vector3.one * 0.5f;
            _maxDiameter = Mathf.Max(1f, maxDiameter);
            _duration = Mathf.Max(0.08f, duration);
            _color = color;
            _age = 0f;
            _active = true;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_active) return;
            _age += Time.deltaTime;
            float t = _age / _duration;
            if (t >= 1f)
            {
                _active = false;
                CombatEffectsPool.Instance?.ReleaseShockwave(this);
                return;
            }

            float scale = Mathf.Lerp(0.8f, _maxDiameter, 1f - Mathf.Pow(1f - t, 2f));
            transform.localScale = Vector3.one * scale;
            float alpha = _color.a * (1f - t);
            Color c = new Color(_color.r, _color.g, _color.b, alpha);
            MaterialFactory.SetMaterialColorAndEmission(_mat, c, new Color(c.r, c.g, c.b, 1f) * (2.4f * (1f - t)));
        }
    }

    /// <summary>
    /// Zero-GC UnityEngine.Pool manager for all 14 mechs' projectiles, missiles,
    /// Volcano/Thermal beams, and shield/explosion shockwaves.
    /// </summary>
    public sealed class CombatEffectsPool : MonoBehaviour
    {
        public static CombatEffectsPool Instance { get; private set; }

        private ObjectPool<ProjectileEntity> _projectilePool;
        private ObjectPool<BeamFlashEffect> _beamPool;
        private ObjectPool<ShockwaveEffect> _shockwavePool;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _projectilePool = new ObjectPool<ProjectileEntity>(
                createFunc: CreateProjectile,
                actionOnGet: p => p.gameObject.SetActive(true),
                actionOnRelease: p => p.gameObject.SetActive(false),
                actionOnDestroy: p => Destroy(p.gameObject),
                collectionCheck: false,
                defaultCapacity: 96,
                maxSize: 320);

            _beamPool = new ObjectPool<BeamFlashEffect>(
                createFunc: CreateBeam,
                actionOnGet: b => b.gameObject.SetActive(true),
                actionOnRelease: b => b.gameObject.SetActive(false),
                actionOnDestroy: b => Destroy(b.gameObject),
                collectionCheck: false,
                defaultCapacity: 24,
                maxSize: 80);

            _shockwavePool = new ObjectPool<ShockwaveEffect>(
                createFunc: CreateShockwave,
                actionOnGet: s => s.gameObject.SetActive(true),
                actionOnRelease: s => s.gameObject.SetActive(false),
                actionOnDestroy: s => Destroy(s.gameObject),
                collectionCheck: false,
                defaultCapacity: 32,
                maxSize: 120);
        }

        public void SpawnProjectile(
            MechUnitController owner,
            WeaponDefinition weapon,
            float redlineMultiplier,
            Vector3 origin,
            Vector3 direction,
            Vector3 targetPoint,
            MechUnitController homingTarget,
            Color color,
            float scale,
            bool isMissile)
        {
            ProjectileEntity p = _projectilePool.Get();
            p.Launch(owner, weapon, redlineMultiplier, origin, direction, targetPoint, homingTarget, color, scale, isMissile);
        }

        public void SpawnBeam(Vector3 start, Vector3 end, float width, float duration, Color color)
        {
            BeamFlashEffect b = _beamPool.Get();
            b.Show(start, end, width, duration, color);
        }

        public void SpawnShockwave(Vector3 pos, float maxDiameter, float duration, Color color)
        {
            ShockwaveEffect s = _shockwavePool.Get();
            s.Play(pos, maxDiameter, duration, color);
        }

        public void ReleaseProjectile(ProjectileEntity p) => _projectilePool.Release(p);
        public void ReleaseBeam(BeamFlashEffect b) => _beamPool.Release(b);
        public void ReleaseShockwave(ShockwaveEffect s) => _shockwavePool.Release(s);

        private ProjectileEntity CreateProjectile()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "PooledProjectile";
            go.transform.SetParent(transform, false);
            Destroy(go.GetComponent<Collider>());
            ProjectileEntity entity = go.AddComponent<ProjectileEntity>();
            entity.InitVisual();
            go.SetActive(false);
            return entity;
        }

        private BeamFlashEffect CreateBeam()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "PooledBeam";
            go.transform.SetParent(transform, false);
            Destroy(go.GetComponent<Collider>());
            BeamFlashEffect beam = go.AddComponent<BeamFlashEffect>();
            beam.InitVisual();
            go.SetActive(false);
            return beam;
        }

        private ShockwaveEffect CreateShockwave()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PooledShockwave";
            go.transform.SetParent(transform, false);
            Destroy(go.GetComponent<Collider>());
            ShockwaveEffect fx = go.AddComponent<ShockwaveEffect>();
            fx.InitVisual();
            go.SetActive(false);
            return fx;
        }
    }
}
