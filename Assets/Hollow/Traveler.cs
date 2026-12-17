using UnityEngine;
using UnityEngine.InputSystem;

namespace Hollow
{
    /// <summary>Feet-rooted third-person controller. The owner manages cursor state and target selection.</summary>
    public sealed class Traveler : MonoBehaviour
    {
        [Header("Orbit")]
        [SerializeField, Range(2f, 8f)] float distance = 5f;
        [SerializeField] float shoulder = 1.03f;
        [SerializeField] float mouseDegreesPerPixel = 0.105f;
        [SerializeField] LayerMask scenery = 1;

        [Header("Locomotion")]
        [SerializeField] float runSpeed = 4.3f;
        [SerializeField] float sprintSpeed = 7.4f;
        [SerializeField] float jumpHeight = 1.2f;
        const float Gravity = 24f;

        public float Speed { get; private set; }
        public bool Grounded { get; private set; }
        public bool Frozen { get; set; }
        public bool ExternalInput { get; set; }
        public float Yaw { get; private set; }
        public Transform Focus { get; set; }

        readonly RaycastHit[] people = new RaycastHit[16];
        Camera view;
        CharacterController body;
        Renderer[] model;
        bool hidden;
        float pitch = 3f, arm, lateral, lift;
        Vector3 velocity;
        float vertical, jumpBuffer, grace;

        public void Init(Camera cam, Transform visual)
        {
            view = cam;
            view.nearClipPlane = 0.055f;
            model = visual.GetComponentsInChildren<Renderer>(true);
            gameObject.layer = 2; // Ignore Raycast. Only the world should stop the camera.
            body = gameObject.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.center = Vector3.up * 0.9f;
            body.radius = 0.34f;
            body.skinWidth = 0.035f;
            body.slopeLimit = 47f;
            body.stepOffset = 0.32f;
            body.minMoveDistance = 0f;
            Yaw = transform.eulerAngles.y;
            Warp(transform.position);
        }

        void LateUpdate()
        {
            if (view && !Frozen) PlaceCamera(Time.deltaTime, false);
        }

        void PlaceCamera(float dt, bool snap)
        {
            // Start inside the player's capsule and sweep the entire diagonal,
            // including the shoulder offset, so swapping sides cannot cross a wall.
            Vector3 pivot = transform.position + Vector3.up * 1.44f;
            float blend = snap ? 1f : 1f - Mathf.Exp(-12f * dt);
            bool indoors=Ward.Room(transform.position,.72f)>=0;
            float side=indoors?Mathf.Sign(shoulder)*.47f:shoulder;
            lateral = Mathf.Lerp(lateral, Focus ? 0.25f : side, blend);
            lift = Mathf.Lerp(lift, transform.position.y, blend);
            float offset = 0.32f + Mathf.Clamp(lift - transform.position.y, -0.3f, 0.3f);
            Quaternion orbit = Quaternion.Euler(pitch, Yaw, 0f);
            Vector3 boom = orbit * new Vector3(lateral, offset, indoors?-Mathf.Min(distance,2.15f):-distance);
            float reach = boom.magnitude;
            Vector3 direction = boom / reach;
            if (Physics.SphereCast(pivot, 0.21f, direction, out RaycastHit hit,
                    reach, scenery, QueryTriggerInteraction.Ignore))
                reach = Mathf.Max(0f, hit.distance - 0.03f);

            // Keep the lens clear of people without including their capsules in ground tests.
            int count=Physics.SphereCastNonAlloc(pivot,.17f,direction,people,reach,1<<2,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(people[i].collider!=body)reach=Mathf.Min(reach,Mathf.Max(0,people[i].distance-.03f));

            // Retract immediately, ease back out once the obstruction clears.
            arm = snap || arm > reach ? reach : Mathf.Lerp(arm, reach, blend);
            view.transform.SetPositionAndRotation(pivot + direction * arm, orbit);
            SetHidden(arm < (hidden ? 0.82f : 0.68f));
        }

        void SetHidden(bool value)
        {
            if (hidden == value) return;
            hidden = value;
            foreach (Renderer piece in model)
                if (piece) piece.forceRenderingOff = value;
        }

        void OnDisable() => SetHidden(false);

        void Update()
        {
            if (!body || Frozen || ExternalInput || Time.deltaTime <= 0f) return;
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Mouse mouse = Mouse.current;
            Vector2 move = Vector2.zero, look = Vector2.zero;
            bool sprint = false, jump = false, swap = false;
            if (keys != null)
            {
                move.x = keys.dKey.ReadValue() - keys.aKey.ReadValue();
                move.y = keys.wKey.ReadValue() - keys.sKey.ReadValue();
                sprint = keys.shiftKey.isPressed;
                jump = keys.spaceKey.wasPressedThisFrame;
                swap = keys.qKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                look = mouse.delta.ReadValue() * mouseDegreesPerPixel;
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f) distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 0.5f, 2f, 8f);
            }
            if (pad != null)
            {
                move += pad.leftStick.ReadValue();
                look += pad.rightStick.ReadValue() * (155f * Time.deltaTime);
                sprint |= pad.leftStickButton.isPressed || pad.leftTrigger.isPressed;
                jump |= pad.buttonSouth.wasPressedThisFrame;
                swap |= pad.leftShoulder.wasPressedThisFrame;
            }
            if (swap) shoulder = -shoulder;
            Step(move, look, sprint, jump, Time.deltaTime);
        }

        /// <summary>Move in camera space. Look is a delta in degrees, positive right and up.</summary>
        public void Step(Vector2 move, Vector2 look, bool sprint, bool jump, float dt)
        {
            if (Frozen || !body || dt <= 0f) return;
            if (Focus)
            {
                Vector3 to = Focus.position - transform.position;
                float horizontal = new Vector2(to.x, to.z).magnitude;
                float blend = 1f - Mathf.Exp(-10f * dt);
                if (horizontal > 0.08f)
                    Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, blend);
                float elevation = Mathf.Atan2(0.9f - to.y, horizontal + distance) * Mathf.Rad2Deg;
                pitch = Mathf.Lerp(pitch, Mathf.Clamp(elevation + 5f, -20f, 48f), blend);
                Face(Focus.position);
            }
            else
            {
                Yaw = Mathf.Repeat(Yaw + look.x, 360f);
                pitch = Mathf.Clamp(pitch - look.y, -55f, 68f);
            }

            move = Vector2.ClampMagnitude(move, 1f);
            Vector3 desired = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(move.x, 0f, move.y);
            if (!Focus && desired.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(desired), dt * 780f);
            velocity = Vector3.MoveTowards(velocity, desired * (sprint ? sprintSpeed : runSpeed),
                (Grounded ? 36f : 14f) * dt);

            grace = Grounded ? 0.105f : grace - dt;
            jumpBuffer = jump ? 0.13f : jumpBuffer - dt;
            if (grace > 0f && jumpBuffer > 0f)
            {
                vertical = Mathf.Sqrt(2f * Gravity * jumpHeight);
                grace = jumpBuffer = 0f;
            }
            else if (Grounded) vertical = -Mathf.Max(3f, velocity.magnitude);
            vertical = Mathf.Max(vertical - Gravity * dt, -40f);
            Vector3 start = transform.position;
            CollisionFlags flags = body.Move((velocity + Vector3.up * vertical) * dt);
            Grounded = (flags & CollisionFlags.Below) != 0;
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;
            Vector3 traveled = transform.position - start;
            traveled.y = 0f;
            Speed = traveled.magnitude / dt;
        }

        public void Face(Vector3 worldPoint)
        {
            Vector3 direction = worldPoint - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        public void ResetView()
        {
            distance=5f; shoulder=1.03f; pitch=3f; Yaw=20f;
            transform.rotation=Quaternion.identity;
        }

        public void Warp(Vector3 feet,float heading){
            pitch=heading==171?26:3;Yaw=heading;
            transform.rotation=Quaternion.Euler(0,heading,0);
            Warp(feet);
        }

        public void Warp(Vector3 feet)
        {
            body.enabled = false;
            transform.position = feet;
            body.enabled = true;
            Focus = null;
            velocity = Vector3.zero;
            Speed = vertical = grace = jumpBuffer = 0f;
            Grounded = Physics.SphereCast(feet + Vector3.up * 0.4f, 0.29f,
                Vector3.down, out _, 0.18f, scenery, QueryTriggerInteraction.Ignore);
            PlaceCamera(0f, true);
        }
    }
}
