using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.Character
{
    /// <summary>
    /// Detailed stylized character builder with:
    /// - Multi-part anatomy (shoulders, upper/lower limbs, hands, boots, ears, brows, collar, belt buckle)
    /// - Distinct Police Officer uniform (khaki/navy, epaulets, silver badge, police cap, utility belt)
    /// - RightHandWeaponMount showing detailed 3D Pistol / SMG / Shotgun / Launcher / Grenade in hand!
    /// - Limb list exposed for real limb-by-limb ragdoll physics on hits/crashes
    /// </summary>
    public class VoxelCharacterBuilder : MonoBehaviour
    {
        public Transform VisualRoot { get; private set; }
        public Transform HeadPivot { get; private set; }
        public Transform TorsoPivot { get; private set; }
        public Transform LeftArmPivot { get; private set; }
        public Transform RightArmPivot { get; private set; }
        public Transform LeftLegPivot { get; private set; }
        public Transform RightLegPivot { get; private set; }
        public Transform RightHandMount { get; private set; }
        public Transform MuzzlePoint { get; private set; }
        public int EquippedWeaponKind { get; private set; }
        public bool HasWeaponEquipped => EquippedWeaponKind > 0;

        private GameObject _currentWeaponObj;
        private GameObject _muzzleFlashObj;
        private float _flashTimer;

        public void Build(CharacterCustomizationData data, bool isPoliceUniform = false, bool isFemaleStyle = false)
        {
            if (data == null) data = new CharacterCustomizationData();
            if (VisualRoot != null) Destroy(VisualRoot.gameObject);

            VisualRoot = new GameObject("CharacterBody").transform;
            VisualRoot.SetParent(transform, false);
            float scale = Mathf.Clamp(data.bodyScale, 0.88f, 1.5f);
            VisualRoot.localScale = Vector3.one * scale;

            Color skinCol  = Palette.SkinTones[Mathf.Abs(data.skinColorIndex) % Palette.SkinTones.Length];
            Color hairCol  = Palette.HairColors[Mathf.Abs(data.hairColorIndex) % Palette.HairColors.Length];
            Color shirtCol = isPoliceUniform ? Palette.Hex("#B89F72") : Palette.ClothingColors[Mathf.Abs(data.shirtColorIndex) % Palette.ClothingColors.Length];
            Color pantsCol = isPoliceUniform ? Palette.Hex("#9E865B") : Palette.ClothingColors[Mathf.Abs(data.pantsColorIndex) % Palette.ClothingColors.Length];
            Color shoeCol  = isPoliceUniform ? Palette.Hex("#1A1C20") : Palette.ShoeColors[Mathf.Abs(data.shoeColorIndex) % Palette.ShoeColors.Length];

            Material skinMat   = Palette.CreateMaterial(skinCol, 0.22f);
            Material hairMat   = Palette.CreateMaterial(hairCol, 0.14f);
            Material shirtMat  = Palette.CreateMaterial(shirtCol, 0.16f);
            Material pantsMat  = Palette.CreateMaterial(pantsCol, 0.14f);
            Material shoeMat   = Palette.CreateMaterial(shoeCol, 0.30f);
            Material darkMat   = Palette.CreateMaterial(Palette.TireDark, 0.45f);
            Material silverMat = Palette.CreateMaterial(Palette.ChromeSilver, 0.72f, 0.65f);
            Material goldMat   = Palette.CreateMaterial(Palette.AccentMarigold, 0.50f, 0.35f);
            Material navyMat   = Palette.CreateMaterial(Palette.Hex("#1B2D52"), 0.25f);
            Material redMat    = Palette.CreateMaterial(Palette.CarRed, 0.35f);

            // Soft grounded contact shadow disc beneath feet (zero floating look!)
            var sh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sh.name = "ContactShadow";
            sh.transform.SetParent(VisualRoot, false);
            sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            sh.transform.localScale = new Vector3(0.76f, 0.01f, 0.76f);
            sh.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(new Color(0.05f, 0.05f, 0.07f, 0.42f), 0f);
            Destroy(sh.GetComponent<Collider>());

            // --- LEGS (Hip -> Thigh -> Knee -> Shin -> Detailed Boot with Sole) ---
            LeftLegPivot = BuildDetailedLeg("LeftLeg", VisualRoot, new Vector3(-0.14f, 0.76f, 0f), pantsMat, shoeMat, darkMat);
            RightLegPivot = BuildDetailedLeg("RightLeg", VisualRoot, new Vector3(0.14f, 0.76f, 0f), pantsMat, shoeMat, darkMat);

            // --- TORSO ---
            TorsoPivot = new GameObject("Torso").transform;
            TorsoPivot.SetParent(VisualRoot, false);
            TorsoPivot.localPosition = new Vector3(0f, 0.76f, 0f);

            MakeBlock("Pelvis", TorsoPivot, new Vector3(0f, 0.05f, 0f), new Vector3(0.54f, 0.16f, 0.32f), pantsMat);
            MakeBlock("PantsPocketL", TorsoPivot, new Vector3(-0.24f, 0.02f, 0.14f), new Vector3(0.08f, 0.10f, 0.05f), darkMat);
            MakeBlock("PantsPocketR", TorsoPivot, new Vector3(0.24f, 0.02f, 0.14f), new Vector3(0.08f, 0.10f, 0.05f), darkMat);
            MakeBlock("Belt", TorsoPivot, new Vector3(0f, 0.13f, 0f), new Vector3(0.57f, 0.08f, 0.35f), isPoliceUniform ? darkMat : shoeMat);
            MakeBlock("Buckle", TorsoPivot, new Vector3(0f, 0.13f, 0.18f), new Vector3(0.12f, 0.07f, 0.03f), isPoliceUniform ? silverMat : goldMat);
            MakeBlock("Chest", TorsoPivot, new Vector3(0f, 0.42f, 0f), new Vector3(0.58f, 0.50f, 0.35f), shirtMat);
            MakeBlock("Collar", TorsoPivot, new Vector3(0f, 0.67f, 0.04f), new Vector3(0.32f, 0.08f, 0.26f), isPoliceUniform ? navyMat : shirtMat);
            // Chest pockets + crisp shirt placket & buttons
            MakeBlock("PocketL", TorsoPivot, new Vector3(-0.15f, 0.48f, 0.18f), new Vector3(0.14f, 0.13f, 0.03f), shirtMat);
            MakeBlock("PocketR", TorsoPivot, new Vector3(0.15f, 0.48f, 0.18f), new Vector3(0.14f, 0.13f, 0.03f), shirtMat);
            MakeBlock("Placket", TorsoPivot, new Vector3(0f, 0.44f, 0.175f), new Vector3(0.05f, 0.44f, 0.02f), isPoliceUniform ? navyMat : darkMat);
            MakeBlock("Btn1", TorsoPivot, new Vector3(0f, 0.56f, 0.19f), new Vector3(0.035f, 0.035f, 0.02f), goldMat);
            MakeBlock("Btn2", TorsoPivot, new Vector3(0f, 0.42f, 0.19f), new Vector3(0.035f, 0.035f, 0.02f), goldMat);
            MakeBlock("Btn3", TorsoPivot, new Vector3(0f, 0.28f, 0.19f), new Vector3(0.035f, 0.035f, 0.02f), goldMat);

            if (isPoliceUniform)
            {
                // Unmistakable Police Officer details: epaulets, badge, belt pouches, tie
                MakeBlock("EpauletL", TorsoPivot, new Vector3(-0.26f, 0.68f, 0f), new Vector3(0.15f, 0.04f, 0.16f), navyMat);
                MakeBlock("EpauletR", TorsoPivot, new Vector3(0.26f, 0.68f, 0f), new Vector3(0.15f, 0.04f, 0.16f), navyMat);
                MakeBlock("StarL", TorsoPivot, new Vector3(-0.26f, 0.71f, 0f), new Vector3(0.06f, 0.03f, 0.06f), goldMat);
                MakeBlock("StarR", TorsoPivot, new Vector3(0.26f, 0.71f, 0f), new Vector3(0.06f, 0.03f, 0.06f), goldMat);
                MakeBlock("PoliceBadge", TorsoPivot, new Vector3(-0.15f, 0.54f, 0.20f), new Vector3(0.09f, 0.10f, 0.03f), silverMat);
                MakeBlock("Tie", TorsoPivot, new Vector3(0f, 0.46f, 0.19f), new Vector3(0.08f, 0.34f, 0.03f), navyMat);
                MakeBlock("BeltPouchL", TorsoPivot, new Vector3(-0.26f, 0.13f, 0.12f), new Vector3(0.10f, 0.12f, 0.08f), darkMat);
                MakeBlock("BeltPouchR", TorsoPivot, new Vector3(0.26f, 0.13f, 0.12f), new Vector3(0.10f, 0.12f, 0.08f), darkMat);
            }

            // --- ARMS (Shoulder cap -> Upper arm -> Forearm -> Hand + Weapon Mount!) ---
            LeftArmPivot = BuildDetailedArm("LeftArm", TorsoPivot, new Vector3(-0.39f, 0.62f, 0f), shirtMat, skinMat, false);
            RightArmPivot = BuildDetailedArm("RightArm", TorsoPivot, new Vector3(0.39f, 0.62f, 0f), shirtMat, skinMat, true);

            // --- HEAD (Neck -> Sculpted Head -> Ears -> Eyes -> Brows -> Nose -> Mouth) ---
            HeadPivot = new GameObject("Head").transform;
            HeadPivot.SetParent(TorsoPivot, false);
            HeadPivot.localPosition = new Vector3(0f, 0.70f, 0f);

            MakeBlock("Neck", HeadPivot, new Vector3(0f, 0.04f, 0f), new Vector3(0.20f, 0.12f, 0.20f), skinMat);
            MakeBlock("Skull", HeadPivot, new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.46f, 0.45f), skinMat);
            MakeBlock("EarL", HeadPivot, new Vector3(-0.24f, 0.28f, -0.02f), new Vector3(0.06f, 0.14f, 0.08f), skinMat);
            MakeBlock("EarR", HeadPivot, new Vector3(0.24f, 0.28f, -0.02f), new Vector3(0.06f, 0.14f, 0.08f), skinMat);
            MakeBlock("EyeL", HeadPivot, new Vector3(-0.11f, 0.31f, 0.23f), new Vector3(0.07f, 0.08f, 0.03f), darkMat);
            MakeBlock("EyeR", HeadPivot, new Vector3(0.11f, 0.31f, 0.23f), new Vector3(0.07f, 0.08f, 0.03f), darkMat);
            MakeBlock("BrowL", HeadPivot, new Vector3(-0.11f, 0.38f, 0.23f), new Vector3(0.10f, 0.035f, 0.03f), hairMat);
            MakeBlock("BrowR", HeadPivot, new Vector3(0.11f, 0.38f, 0.23f), new Vector3(0.10f, 0.035f, 0.03f), hairMat);
            MakeBlock("Nose", HeadPivot, new Vector3(0f, 0.24f, 0.25f), new Vector3(0.07f, 0.08f, 0.07f), skinMat);
            MakeBlock("Mouth", HeadPivot, new Vector3(0f, 0.15f, 0.235f), new Vector3(0.13f, 0.03f, 0.02f), isPoliceUniform ? hairMat : darkMat);

            if (isPoliceUniform)
            {
                // Distinct Police Peak Cap + red/blue band + Aviator shades
                MakeBlock("PolCapBase", HeadPivot, new Vector3(0f, 0.52f, 0f), new Vector3(0.51f, 0.14f, 0.50f), navyMat);
                MakeBlock("PolCapTop", HeadPivot, new Vector3(0f, 0.60f, -0.02f), new Vector3(0.55f, 0.08f, 0.54f), navyMat);
                MakeBlock("PolCapBand", HeadPivot, new Vector3(0f, 0.49f, 0.02f), new Vector3(0.52f, 0.04f, 0.51f), redMat);
                MakeBlock("PolBrim", HeadPivot, new Vector3(0f, 0.46f, 0.30f), new Vector3(0.44f, 0.04f, 0.20f), darkMat);
                MakeBlock("PolBadgeCap", HeadPivot, new Vector3(0f, 0.56f, 0.26f), new Vector3(0.09f, 0.09f, 0.03f), goldMat);
                MakeBlock("ShadesL", HeadPivot, new Vector3(-0.11f, 0.32f, 0.25f), new Vector3(0.16f, 0.09f, 0.04f), darkMat);
                MakeBlock("ShadesR", HeadPivot, new Vector3(0.11f, 0.32f, 0.25f), new Vector3(0.16f, 0.09f, 0.04f), darkMat);
            }
            else
            {
                BuildHair(HeadPivot, isFemaleStyle ? HairStyle.Long : (HairStyle)(Mathf.Abs(data.hairStyleIndex) % 5), hairMat);
                if (isFemaleStyle)
                {
                    // Traditional bindi dot, earrings & colorful dupatta drape for clear male/female differentiation
                    MakeBlock("Bindi", HeadPivot, new Vector3(0f, 0.39f, 0.24f), new Vector3(0.045f, 0.045f, 0.02f), redMat);
                    MakeBlock("EarringL", HeadPivot, new Vector3(-0.25f, 0.20f, -0.01f), new Vector3(0.04f, 0.08f, 0.04f), goldMat);
                    MakeBlock("EarringR", HeadPivot, new Vector3(0.25f, 0.20f, -0.01f), new Vector3(0.04f, 0.08f, 0.04f), goldMat);
                    var drape = MakeBlock("Dupatta", TorsoPivot, new Vector3(0f, 0.44f, 0.19f), new Vector3(0.18f, 0.56f, 0.05f), goldMat);
                    drape.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
                    MakeBlock("SariWrap", TorsoPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.56f, 0.36f, 0.34f), shirtMat);
                }
                else
                {
                    BuildAccessory(HeadPivot, TorsoPivot, (AccessoryType)(Mathf.Abs(data.accessoryIndex) % 5), goldMat, darkMat, shirtMat);
                }
            }
        }

        private Transform BuildDetailedLeg(string name, Transform parent, Vector3 pos, Material pantsMat, Material shoeMat, Material soleMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            MakeBlock(name + "_Thigh", pivot, new Vector3(0f, -0.18f, 0f), new Vector3(0.22f, 0.34f, 0.24f), pantsMat);
            MakeBlock(name + "_Knee",  pivot, new Vector3(0f, -0.36f, 0.02f), new Vector3(0.20f, 0.12f, 0.22f), pantsMat);
            MakeBlock(name + "_Shin",  pivot, new Vector3(0f, -0.52f, 0f), new Vector3(0.19f, 0.24f, 0.21f), pantsMat);
            MakeBlock(name + "_Boot",  pivot, new Vector3(0f, -0.68f, 0.04f), new Vector3(0.22f, 0.14f, 0.31f), shoeMat);
            MakeBlock(name + "_Toe",   pivot, new Vector3(0f, -0.69f, 0.18f), new Vector3(0.20f, 0.09f, 0.06f), soleMat);
            MakeBlock(name + "_Sole",  pivot, new Vector3(0f, -0.75f, 0.04f), new Vector3(0.23f, 0.04f, 0.32f), soleMat);
            return pivot;
        }

        private Transform BuildDetailedArm(string name, Transform parent, Vector3 pos, Material sleeveMat, Material skinMat, bool isRight)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            MakeBlock(name + "_Shoulder", pivot, new Vector3(0f, -0.02f, 0f), new Vector3(0.21f, 0.18f, 0.22f), sleeveMat);
            MakeBlock(name + "_Upper",    pivot, new Vector3(0f, -0.20f, 0f), new Vector3(0.18f, 0.24f, 0.19f), sleeveMat);
            MakeBlock(name + "_Forearm",  pivot, new Vector3(0f, -0.40f, 0.02f), new Vector3(0.15f, 0.24f, 0.16f), skinMat);
            // Subtle wristwatch / bracelet accent on wrist for extra character detail!
            MakeBlock(name + "_Wristband", pivot, new Vector3(0f, -0.49f, 0.025f), new Vector3(0.162f, 0.045f, 0.172f), isRight ? Palette.CreateMaterial(Palette.TireDark, 0.5f) : Palette.CreateMaterial(Palette.AccentMarigold, 0.5f));
            MakeBlock(name + "_Hand",     pivot, new Vector3(0f, -0.56f, 0.03f), new Vector3(0.15f, 0.15f, 0.16f), skinMat);

            if (isRight)
            {
                RightHandMount = new GameObject("RightHandWeaponMount").transform;
                RightHandMount.SetParent(pivot, false);
                RightHandMount.localPosition = new Vector3(0f, -0.56f, 0.12f);
            }
            return pivot;
        }

        public void EquipWeaponVisual(int weaponKind)
        {
            if (RightHandMount == null) return;
            if (_currentWeaponObj != null) Destroy(_currentWeaponObj);
            EquippedWeaponKind = weaponKind;
            if (weaponKind == 0) return; // Fist

            _currentWeaponObj = new GameObject($"HeldWeapon_{weaponKind}");
            _currentWeaponObj.transform.SetParent(RightHandMount, false);
            _currentWeaponObj.transform.localPosition = Vector3.zero;
            _currentWeaponObj.transform.localRotation = Quaternion.identity;

            // Aim arm straight forward nicely when holding a gun!
            if (RightArmPivot != null) RightArmPivot.localRotation = Quaternion.Euler(-82f, 0f, 0f);

            Material metal = Palette.CreateMaterial(Palette.TireDark, 0.55f, 0.65f);
            Material silver = Palette.CreateMaterial(Palette.ChromeSilver, 0.7f, 0.75f);
            Material wood = Palette.CreateMaterial(Palette.DoorWood, 0.25f);
            Material olive = Palette.CreateMaterial(Palette.Hex("#4B5B38"), 0.25f);
            Material flashMat = Palette.CreateMaterial(Palette.AccentMarigold, 0.9f, 0f, true);

            float muzzleZ = 0.55f;
            if (weaponKind == 1) // Pistol
            {
                MakeBlock("Grip",   _currentWeaponObj.transform, new Vector3(0f, -0.05f, 0.02f), new Vector3(0.08f, 0.16f, 0.10f), wood);
                MakeBlock("Slide",  _currentWeaponObj.transform, new Vector3(0f, 0.05f, 0.14f),  new Vector3(0.09f, 0.10f, 0.34f), metal);
                MakeBlock("Barrel", _currentWeaponObj.transform, new Vector3(0f, 0.05f, 0.34f),  new Vector3(0.05f, 0.05f, 0.12f), silver);
                muzzleZ = 0.44f;
            }
            else if (weaponKind == 2) // SMG
            {
                MakeBlock("Body",   _currentWeaponObj.transform, new Vector3(0f, 0.04f, 0.18f),  new Vector3(0.11f, 0.15f, 0.46f), metal);
                MakeBlock("Mag",    _currentWeaponObj.transform, new Vector3(0f, -0.10f, 0.22f), new Vector3(0.06f, 0.22f, 0.08f), silver);
                MakeBlock("Barrel", _currentWeaponObj.transform, new Vector3(0f, 0.06f, 0.48f),  new Vector3(0.05f, 0.05f, 0.22f), metal);
                muzzleZ = 0.62f;
            }
            else if (weaponKind == 3) // Shotgun
            {
                MakeBlock("Stock",  _currentWeaponObj.transform, new Vector3(0f, 0.02f, -0.05f), new Vector3(0.10f, 0.12f, 0.32f), wood);
                MakeBlock("Pump",   _currentWeaponObj.transform, new Vector3(0f, 0.01f, 0.36f),  new Vector3(0.11f, 0.09f, 0.22f), wood);
                MakeBlock("Barrel", _currentWeaponObj.transform, new Vector3(0f, 0.07f, 0.42f),  new Vector3(0.08f, 0.08f, 0.68f), metal);
                muzzleZ = 0.80f;
            }
            else if (weaponKind == 4) // Rocket Launcher
            {
                MakeBlock("Tube",   _currentWeaponObj.transform, new Vector3(0f, 0.12f, 0.26f),  new Vector3(0.20f, 0.20f, 1.05f), olive);
                MakeBlock("Tip",    _currentWeaponObj.transform, new Vector3(0f, 0.12f, 0.82f),  new Vector3(0.22f, 0.22f, 0.14f), Palette.CreateMaterial(Palette.CarRed, 0.3f));
                muzzleZ = 0.92f;
            }
            else if (weaponKind == 6) // Police Wooden Lathi / Baton Stick!
            {
                MakeBlock("Grip",  _currentWeaponObj.transform, new Vector3(0f, 0.02f, 0.06f), new Vector3(0.07f, 0.07f, 0.24f), metal);
                MakeBlock("Shaft", _currentWeaponObj.transform, new Vector3(0f, 0.02f, 0.54f), new Vector3(0.065f, 0.065f, 0.86f), wood);
                MakeBlock("Tip",   _currentWeaponObj.transform, new Vector3(0f, 0.02f, 0.99f), new Vector3(0.075f, 0.075f, 0.08f), silver);
                muzzleZ = 1.02f;
            }
            else if (weaponKind == 7) // Heavy Sniper Rifle with scope!
            {
                MakeBlock("Stock",  _currentWeaponObj.transform, new Vector3(0f, 0.02f, -0.10f), new Vector3(0.10f, 0.14f, 0.36f), wood);
                MakeBlock("Body",   _currentWeaponObj.transform, new Vector3(0f, 0.06f, 0.22f),  new Vector3(0.09f, 0.11f, 0.44f), metal);
                MakeBlock("Scope",  _currentWeaponObj.transform, new Vector3(0f, 0.16f, 0.22f),  new Vector3(0.07f, 0.07f, 0.28f), metal);
                MakeBlock("Barrel", _currentWeaponObj.transform, new Vector3(0f, 0.07f, 0.72f),  new Vector3(0.045f, 0.045f, 0.76f), silver);
                muzzleZ = 1.14f;
            }
            else if (weaponKind == 8) // Sticky Bomb Charge Pack
            {
                MakeBlock("Pack",  _currentWeaponObj.transform, new Vector3(0f, 0.03f, 0.08f), new Vector3(0.18f, 0.10f, 0.14f), metal);
                MakeBlock("LED",   _currentWeaponObj.transform, new Vector3(0f, 0.09f, 0.08f), new Vector3(0.05f, 0.03f, 0.05f), Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true));
                muzzleZ = 0.20f;
            }
            else // Grenade
            {
                MakeBlock("Body", _currentWeaponObj.transform, new Vector3(0f, 0.02f, 0.08f), new Vector3(0.15f, 0.18f, 0.15f), olive);
                MakeBlock("Pin",  _currentWeaponObj.transform, new Vector3(0f, 0.13f, 0.08f), new Vector3(0.08f, 0.05f, 0.06f), silver);
                muzzleZ = 0.20f;
            }

            MuzzlePoint = new GameObject("MuzzlePoint").transform;
            MuzzlePoint.SetParent(_currentWeaponObj.transform, false);
            MuzzlePoint.localPosition = new Vector3(0f, 0.06f, muzzleZ);

            _muzzleFlashObj = MakeBlock("MuzzleFlash", MuzzlePoint, Vector3.zero, Vector3.one * 0.26f, flashMat);
            _muzzleFlashObj.SetActive(false);
        }

        public void TriggerMuzzleFlash()
        {
            if (_muzzleFlashObj == null) return;
            _muzzleFlashObj.SetActive(true);
            _muzzleFlashObj.transform.localRotation = Quaternion.Euler(Random.Range(0, 90), Random.Range(0, 90), 0);
            _flashTimer = 0.08f;
            // Subtle arm recoil kick
            if (RightArmPivot != null) RightArmPivot.localRotation = Quaternion.Euler(-104f, 0f, 0f);
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _muzzleFlashObj != null)
                    _muzzleFlashObj.SetActive(false);
            }
        }

        private void BuildHair(Transform head, HairStyle style, Material hairMat)
        {
            switch (style)
            {
                case HairStyle.ShortBlock:
                    MakeBlock("HairTop", head, new Vector3(0f, 0.52f, -0.02f), new Vector3(0.49f, 0.12f, 0.48f), hairMat);
                    MakeBlock("HairBack", head, new Vector3(0f, 0.36f, -0.22f), new Vector3(0.48f, 0.28f, 0.08f), hairMat);
                    break;
                case HairStyle.Spiky:
                    MakeBlock("HairBase", head, new Vector3(0f, 0.51f, 0f), new Vector3(0.48f, 0.10f, 0.47f), hairMat);
                    for (int i = -1; i <= 1; i++)
                    {
                        var sp = MakeBlock($"Spike_{i}", head, new Vector3(i * 0.14f, 0.60f, 0.04f), new Vector3(0.10f, 0.16f, 0.12f), hairMat);
                        sp.transform.localRotation = Quaternion.Euler(14f, 0f, -i * 10f);
                    }
                    break;
                case HairStyle.SidePart:
                    MakeBlock("HairTop", head, new Vector3(0.03f, 0.53f, 0f), new Vector3(0.50f, 0.12f, 0.48f), hairMat);
                    MakeBlock("HairSweep", head, new Vector3(0.09f, 0.45f, 0.22f), new Vector3(0.30f, 0.10f, 0.06f), hairMat);
                    break;
                case HairStyle.Long:
                    MakeBlock("HairTop", head, new Vector3(0f, 0.52f, -0.02f), new Vector3(0.50f, 0.12f, 0.49f), hairMat);
                    MakeBlock("HairBackLong", head, new Vector3(0f, 0.14f, -0.23f), new Vector3(0.48f, 0.64f, 0.10f), hairMat);
                    break;
            }
        }

        private void BuildAccessory(Transform head, Transform torso, AccessoryType acc, Material accentMat, Material darkMat, Material clothMat)
        {
            switch (acc)
            {
                case AccessoryType.Cap:
                    MakeBlock("CapCrown", head, new Vector3(0f, 0.56f, 0f), new Vector3(0.50f, 0.14f, 0.49f), accentMat);
                    MakeBlock("CapBrim", head, new Vector3(0f, 0.50f, 0.28f), new Vector3(0.44f, 0.05f, 0.22f), accentMat);
                    break;
                case AccessoryType.Turban:
                    var t1 = MakeBlock("TurbanBase", head, new Vector3(0f, 0.54f, 0f), new Vector3(0.56f, 0.20f, 0.55f), accentMat);
                    t1.transform.localRotation = Quaternion.Euler(0f, 0f, -5f);
                    MakeBlock("TurbanTop", head, new Vector3(0.02f, 0.66f, -0.02f), new Vector3(0.44f, 0.12f, 0.44f), clothMat);
                    MakeBlock("TurbanTail", head, new Vector3(-0.22f, 0.25f, -0.26f), new Vector3(0.12f, 0.42f, 0.06f), accentMat);
                    break;
                case AccessoryType.Sunglasses:
                    MakeBlock("ShadesL", head, new Vector3(-0.11f, 0.32f, 0.25f), new Vector3(0.17f, 0.10f, 0.04f), darkMat);
                    MakeBlock("ShadesR", head, new Vector3(0.11f, 0.32f, 0.25f), new Vector3(0.17f, 0.10f, 0.04f), darkMat);
                    MakeBlock("ShadesBridge", head, new Vector3(0f, 0.33f, 0.25f), new Vector3(0.08f, 0.03f, 0.04f), accentMat);
                    break;
                case AccessoryType.Backpack:
                    MakeBlock("PackMain", torso, new Vector3(0f, 0.40f, -0.27f), new Vector3(0.42f, 0.46f, 0.20f), accentMat);
                    MakeBlock("PackStrapL", torso, new Vector3(-0.18f, 0.45f, 0.18f), new Vector3(0.06f, 0.44f, 0.04f), darkMat);
                    MakeBlock("PackStrapR", torso, new Vector3(0.18f, 0.45f, 0.18f), new Vector3(0.06f, 0.44f, 0.04f), darkMat);
                    break;
            }
        }

        private GameObject MakeBlock(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Destroy(go.GetComponent<Collider>());
            return go;
        }

        public void SetFirstPersonVisibility(bool isFirstPerson)
        {
            if (HeadPivot != null)
                HeadPivot.gameObject.SetActive(!isFirstPerson);
        }
    }
}
