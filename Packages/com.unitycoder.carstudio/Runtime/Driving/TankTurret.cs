using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// Turret yaw (Q/E), barrel elevation (Z/X) and firing (F) for generated tanks.
    /// Fires simple physics shells with recoil, muzzle flash and a sound from VehicleAudio.
    /// </summary>
    [AddComponentMenu("Car Studio/Tank Turret")]
    public class TankTurret : MonoBehaviour
    {
        public float yawSpeed = 35f;
        public float pitchSpeed = 12f;
        public float minPitch = -6f;
        public float maxPitch = 18f;
        public float reloadTime = 2f;
        public float recoilDistance = 0.4f;
        public float recoilImpulse = 30000f;

        [Header("Projectile")]
        public bool fireProjectiles = true;
        public float projectileSpeed = 140f;
        public float projectileMass = 15f;
        public float projectileLifetime = 6f;

        GeneratedVehicle gv;
        PlayerVehicleInput input;
        Rigidbody rb;
        VehicleAudio vehicleAudio;
        Light flash;
        Vector3 barrelRest;
        float yaw, pitch, recoil, cooldown, flashTimer;

        public float Yaw { get => yaw; set => yaw = value; }
        public float Pitch { get => pitch; set => pitch = Mathf.Clamp(value, minPitch, maxPitch); }

        void Start()
        {
            gv = GetComponent<GeneratedVehicle>();
            input = GetComponent<PlayerVehicleInput>();
            rb = GetComponent<Rigidbody>();
            vehicleAudio = GetComponent<VehicleAudio>();
            if (gv == null || gv.turret == null) { enabled = false; return; }
            if (gv.barrel != null) barrelRest = gv.barrel.localPosition;
            if (gv.muzzle != null)
            {
                flash = gv.muzzle.gameObject.AddComponent<Light>();
                flash.type = LightType.Point;
                flash.range = 15f;
                flash.intensity = 8f;
                flash.color = new Color(1f, 0.75f, 0.4f);
                flash.enabled = false;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (input != null && input.inputEnabled)
            {
                yaw += CarStudioInput.TurretYaw * yawSpeed * dt;
                pitch = Mathf.Clamp(pitch + CarStudioInput.TurretPitch * pitchSpeed * dt, minPitch, maxPitch);
                if (CarStudioInput.FirePressed) Fire();
            }
            gv.turret.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (gv.barrel != null)
            {
                gv.barrel.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
                recoil = Mathf.MoveTowards(recoil, 0f, dt * recoilDistance / 0.8f);
                gv.barrel.localPosition = barrelRest - gv.barrel.localRotation * Vector3.forward * recoil;
            }
            cooldown -= dt;
            if (flash != null && flashTimer > 0f) { flashTimer -= dt; if (flashTimer <= 0f) flash.enabled = false; }
        }

        public void Fire()
        {
            if (cooldown > 0f || gv.muzzle == null) return;
            cooldown = reloadTime;
            recoil = recoilDistance;
            if (flash != null) { flash.enabled = true; flashTimer = 0.06f; }
            if (vehicleAudio != null) vehicleAudio.PlayShot();
            Vector3 dir = gv.muzzle.forward;
            if (rb != null) rb.AddForceAtPosition(-dir * recoilImpulse, gv.muzzle.position, ForceMode.Impulse);
            if (!fireProjectiles) return;

            var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "Shell";
            shell.transform.position = gv.muzzle.position + dir * 0.3f;
            shell.transform.localScale = Vector3.one * 0.15f;
            var srb = shell.AddComponent<Rigidbody>();
            srb.mass = projectileMass;
            srb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            srb.linearVelocity = dir * projectileSpeed + (rb != null ? rb.linearVelocity : Vector3.zero);
            var shellCol = shell.GetComponent<Collider>();
            foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(shellCol, c);
            Destroy(shell, projectileLifetime);
        }
    }
}
