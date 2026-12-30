using System.Collections.Generic;
using UnityEngine;
using RetroFPS.Weapons;
using RetroFPS.Stats;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Sektör standardı, fiziksel salınımlı ve manyetik vakum mekanizmalı Cephane Paketi (Ammo Pickup).
    /// - Sahneye yerleştirilebilir veya ölen düşmanlardan saçılabilir.
    /// - Yerde hafifçe havada asılı kalır ve döner (Hover & Rotate).
    /// - Oyuncu menzile girdiğinde ve o cephaneye ihtiyacı varsa oyuncunun göğsüne doğru hızla çekilir.
    /// - Toplandığında kinetik bildirim metni ve tok metalik ses çalar.
    /// </summary>
    [DisallowMultipleComponent]
    public class AmmoPickup : MonoBehaviour
    {
        [Header("Cephane Türü & Miktarı")]
        [SerializeField] private AmmoType ammoType = AmmoType.Shells;
        [SerializeField] private int ammoAmount = 4;

        [Header("Vakum & Manyetik Çekim")]
        [SerializeField] private float attractionRadius = 4.5f;
        [SerializeField] private float pickupRadius = 0.95f;
        [SerializeField] private float vacuumSpeed = 8f;
        [SerializeField] private float vacuumAcceleration = 24f;

        [Header("Salınım ve Görsel Efektler")]
        [SerializeField] private bool preserveMaterialColors;
        [SerializeField] private float hoverHeight = 0.5f;
        [SerializeField] private float bobAmplitude = 0.10f;
        [SerializeField] private float bobFrequency = 3.0f;
        [SerializeField] private float rotationSpeed = 90f;
        [SerializeField] private float lifetime = 15f;

        [Header("Düşme (Havada Ölen Düşmanlar)")]
        [SerializeField] private float fallGravity = 22f;
        [SerializeField] private float maxFallSpeed = 30f;
        [SerializeField] private float groundProbeDistance = 200f;

        private static readonly List<AmmoPickup> Active = new List<AmmoPickup>();
        private Transform _playerTransform;

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        /// <summary>Starts attraction without waiting for proximity.</summary>
        public void ForceVacuumToPlayer()
        {
            _isFalling = false;
            _isVacuuming = true;
            _currentVacuumSpeed = Mathf.Max(vacuumSpeed, _currentVacuumSpeed);
        }

        /// <summary>Attracts enabled ammo pickups to the supplied player.</summary>
        public static int PullAllActiveToPlayer(Transform player)
        {
            if (player == null) return 0;
            int count = 0;
            foreach (AmmoPickup pickup in Active)
            {
                if (pickup == null || !pickup.isActiveAndEnabled) continue;
                pickup._playerTransform = player;
                pickup.ForceVacuumToPlayer();
                count++;
            }
            return count;
        }
        private bool _isFalling;
        private float _fallSpeed;
        private PlayerAmmoInventory _playerInventory;
        private bool _isVacuuming = false;
        private float _currentVacuumSpeed;
        private float _lifeTimer = 0f;
        private float _bobTimer = 0f;
        private float _baseY;

        public AmmoType Type => ammoType;
        public int Amount => ammoAmount;

        /// <summary>Sets expiry in seconds; zero keeps a cache pickup available until collection.</summary>
        public void SetLifetime(float seconds) { lifetime = Mathf.Max(0f, seconds); _lifeTimer = 0f; }

        public void Initialize(AmmoType type, int amount, Vector3 spawnPosition)
        {
            ammoType = type;
            ammoAmount = amount;
            transform.position = spawnPosition;
            _baseY = spawnPosition.y;
            SetupVisualColors();
        }

        /// <summary>Makes a dropped pickup fall under gravity onto the ground below before it starts hovering.</summary>
        public void DropToGround()
        {
            _isFalling = true;
            _fallSpeed = 0f;
        }

        private void Start()
        {
            if (!_isFalling) _baseY = transform.position.y;
            _currentVacuumSpeed = vacuumSpeed;
            ResolvePlayer();
            SetupVisualColors();
        }

        private void ResolvePlayer()
        {
            if (_playerTransform != null && _playerInventory != null) return;

            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
            {
                _playerTransform = movement.transform;
                _playerInventory = movement.GetComponent<PlayerAmmoInventory>();
            }
        }

        private void SetupVisualColors()
        {
            if (preserveMaterialColors) return;

            Renderer rend = GetComponentInChildren<Renderer>();
            if (rend == null) return;

            Color glowColor = (ammoType == AmmoType.Shells)
                ? new Color(1.0f, 0.55f, 0.1f) // Amber / Gold for Shotgun Shells
                : new Color(0.1f, 0.85f, 1.0f); // Cyan / Blue for Bolts

            Material mat = rend.material;
            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glowColor);
                if (mat.HasProperty("_Color")) mat.color = glowColor;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", glowColor * 1.5f);
                }
            }
        }

        private void Update()
        {
            _lifeTimer += Time.deltaTime;
            if (lifetime > 0f && _lifeTimer >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            ResolvePlayer();

            if (_playerTransform == null || _playerInventory == null)
            {
                ExecuteIdleBobbing();
                return;
            }

            // Oyuncunun bu cephaneye ihtiyacı var mı?
            bool needsAmmo = _playerInventory.GetCurrentAmmo(ammoType) < _playerInventory.GetMaxAmmo(ammoType);
            Vector3 playerChestPos = _playerTransform.position + Vector3.up * 1.0f;
            float distSq = (playerChestPos - transform.position).sqrMagnitude;

            if (needsAmmo && distSq <= attractionRadius * attractionRadius)
            {
                _isVacuuming = true;
            }

            if (_isVacuuming)
            {
                _currentVacuumSpeed += vacuumAcceleration * Time.deltaTime;
                transform.position = Vector3.MoveTowards(transform.position, playerChestPos, _currentVacuumSpeed * Time.deltaTime);

                if (distSq <= pickupRadius * pickupRadius)
                {
                    if (!needsAmmo)
                    {
                        _isVacuuming = false;
                        _baseY = transform.position.y;
                        _currentVacuumSpeed = vacuumSpeed;
                        return;
                    }
                    Collect();
                }
            }
            else
            {
                ExecuteIdleBobbing();
            }
        }

        private void ExecuteIdleBobbing()
        {
            if (_isFalling)
            {
                UpdateFalling();
                transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
                return;
            }

            _bobTimer += Time.deltaTime * bobFrequency;
            float newY = _baseY + hoverHeight + Mathf.Sin(_bobTimer) * bobAmplitude;
            Vector3 pos = transform.position;
            pos.y = newY;
            transform.position = pos;

            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }

        private void UpdateFalling()
        {
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            // Rest height = ground + hoverHeight, the same height ExecuteIdleBobbing hovers at.
            float restY = float.NegativeInfinity;
            if (Physics.Raycast(pos, Vector3.down, out RaycastHit hit, groundProbeDistance,
                GameLayers.GroundMask, QueryTriggerInteraction.Ignore))
                restY = hit.point.y + hoverHeight;

            if (pos.y <= restY)
            {
                Land(hit.point.y);
                return;
            }

            _fallSpeed = Mathf.Min(_fallSpeed + fallGravity * dt, maxFallSpeed);
            pos.y -= _fallSpeed * dt;
            if (pos.y <= restY)
            {
                Land(hit.point.y);
                return;
            }
            transform.position = pos;
        }

        private void Land(float groundY)
        {
            _isFalling = false;
            _fallSpeed = 0f;
            _baseY = groundY;
            _bobTimer = 0f;
            Vector3 pos = transform.position;
            pos.y = groundY + hoverHeight;
            transform.position = pos;
        }

        private void Collect()
        {
            if (_playerInventory != null)
            {
                int amount = Mathf.RoundToInt(PlayerStats.Get(StatId.AmmoPickupAmount, ammoAmount));
                if (ammoAmount > 0) amount = Mathf.Max(1, amount);
                int added = _playerInventory.AddAmmo(ammoType, amount);
                if (added > 0)
                {
                    // Combat Audio: Cephane doldurma sesi
                    if (CombatAudio.Instance != null)
                    {
                        CombatAudio.Instance.PlayAmmoPickup();
                    }

                    // Hasar sayıları sistemi üzerinden "+X SHELLS" veya "+X BOLTS" göster
                    if (DamageNumberSystem.Instance != null)
                    {
                        DamageNumberSystem.Instance.SpawnAmmoNumber(
                            transform.position + Vector3.up * 0.4f,
                            added,
                            ammoType
                        );
                    }
                }
            }

            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        /// <summary>
        /// Creates a typed drop, retaining the primitive fallback for missing assets.
        /// </summary>
        public static AmmoPickup CreatePickupGameObject(Vector3 position, AmmoType type, int amount)
        {
            AmmoPickup prefab = type switch
            {
                AmmoType.Bolts => Resources.Load<AmmoPickup>("Pickups/Ammo_Bolts"),
                AmmoType.Shells => Resources.Load<AmmoPickup>("Pickups/Ammo_Shells"),
                _ => null
            };
            if (prefab != null)
            {
                AmmoPickup drop = Instantiate(prefab, position, Quaternion.identity);
                drop.Initialize(type, amount, position);
                return drop;
            }

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"AmmoPickup_{type}";
            go.transform.position = position;
            go.transform.localScale = (type == AmmoType.Shells)
                ? new Vector3(0.28f, 0.22f, 0.38f) // Ağır fişek kutusu
                : new Vector3(0.20f, 0.18f, 0.45f); // Ok sadağı

            Collider col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            go.layer = GameLayers.Pickup;

            AmmoPickup pickup = go.AddComponent<AmmoPickup>();
            pickup.Initialize(type, amount, position);
            return pickup;
        }
    }
}
