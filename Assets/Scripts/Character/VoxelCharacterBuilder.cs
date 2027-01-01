using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.Character
{
    /// <summary>
    /// Builds a chunky, original voxel/low-poly character from Unity primitives
    /// with exposed limb pivots for procedural walk/run/idle animation.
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

        public void Build(CharacterCustomizationData data)
        {
            if (data == null) data = new CharacterCustomizationData();

            if (VisualRoot != null)
                Destroy(VisualRoot.gameObject);

            VisualRoot = new GameObject("VoxelBody").transform;
            VisualRoot.SetParent(transform, false);
            float scale = Mathf.Clamp(data.bodyScale, 0.88f, 1.15f);
            VisualRoot.localScale = Vector3.one * scale;

            Color skinCol = Palette.SkinTones[Mathf.Abs(data.skinColorIndex) % Palette.SkinTones.Length];
            Color hairCol = Palette.HairColors[Mathf.Abs(data.hairColorIndex) % Palette.HairColors.Length];
            Color shirtCol = Palette.ClothingColors[Mathf.Abs(data.shirtColorIndex) % Palette.ClothingColors.Length];
            Color pantsCol = Palette.ClothingColors[Mathf.Abs(data.pantsColorIndex) % Palette.ClothingColors.Length];
            Color shoeCol = Palette.ShoeColors[Mathf.Abs(data.shoeColorIndex) % Palette.ShoeColors.Length];

            Material skinMat = Palette.CreateMaterial(skinCol, 0.18f);
            Material hairMat = Palette.CreateMaterial(hairCol, 0.12f);
            Material shirtMat = Palette.CreateMaterial(shirtCol, 0.12f);
            Material pantsMat = Palette.CreateMaterial(pantsCol, 0.10f);
            Material shoeMat = Palette.CreateMaterial(shoeCol, 0.18f);
            Material eyeMat = Palette.CreateMaterial(Palette.TireDark, 0.45f);
            Material accentMat = Palette.CreateMaterial(Palette.AccentMarigold, 0.25f);

            // Legs (hips at y = 0.72)
            LeftLegPivot = CreateLimb("LeftLeg", VisualRoot, new Vector3(-0.14f, 0.72f, 0f),
                new Vector3(0.22f, 0.54f, 0.24f), pantsMat, shoeMat, new Vector3(0.24f, 0.16f, 0.30f), -0.62f);
            RightLegPivot = CreateLimb("RightLeg", VisualRoot, new Vector3(0.14f, 0.72f, 0f),
                new Vector3(0.22f, 0.54f, 0.24f), pantsMat, shoeMat, new Vector3(0.24f, 0.16f, 0.30f), -0.62f);

            // Torso pivot (pelvis at y = 0.72)
            TorsoPivot = new GameObject("Torso").transform;
            TorsoPivot.SetParent(VisualRoot, false);
            TorsoPivot.localPosition = new Vector3(0f, 0.72f, 0f);

            var chest = MakeBlock("Chest", TorsoPivot, new Vector3(0f, 0.34f, 0f), new Vector3(0.56f, 0.64f, 0.34f), shirtMat);
            // Subtle belt/waist stripe
            MakeBlock("Belt", TorsoPivot, new Vector3(0f, 0.04f, 0f), new Vector3(0.58f, 0.09f, 0.36f), shoeMat);

            // Arms (shoulders at torso y = 0.58)
            LeftArmPivot = CreateLimb("LeftArm", TorsoPivot, new Vector3(-0.40f, 0.58f, 0f),
                new Vector3(0.19f, 0.44f, 0.20f), shirtMat, skinMat, new Vector3(0.17f, 0.16f, 0.18f), -0.50f);
            RightArmPivot = CreateLimb("RightArm", TorsoPivot, new Vector3(0.40f, 0.58f, 0f),
                new Vector3(0.19f, 0.44f, 0.20f), shirtMat, skinMat, new Vector3(0.17f, 0.16f, 0.18f), -0.50f);

            // Head (neck at torso y = 0.68)
            HeadPivot = new GameObject("Head").transform;
            HeadPivot.SetParent(TorsoPivot, false);
            HeadPivot.localPosition = new Vector3(0f, 0.68f, 0f);

            MakeBlock("Skull", HeadPivot, new Vector3(0f, 0.24f, 0f), new Vector3(0.48f, 0.48f, 0.48f), skinMat);
            // Eyes & smile
            MakeBlock("EyeL", HeadPivot, new Vector3(-0.11f, 0.27f, 0.245f), new Vector3(0.07f, 0.08f, 0.03f), eyeMat);
            MakeBlock("EyeR", HeadPivot, new Vector3(0.11f, 0.27f, 0.245f), new Vector3(0.07f, 0.08f, 0.03f), eyeMat);
            MakeBlock("Nose", HeadPivot, new Vector3(0f, 0.21f, 0.26f), new Vector3(0.07f, 0.06f, 0.06f), skinMat);

            BuildHair(HeadPivot, (HairStyle)(Mathf.Abs(data.hairStyleIndex) % 5), hairMat);
            BuildAccessory(HeadPivot, TorsoPivot, (AccessoryType)(Mathf.Abs(data.accessoryIndex) % 5), accentMat, eyeMat, shirtMat);

            // Keep chest reference used to avoid unused var warnings
            if (chest != null) { }
        }

        private void BuildHair(Transform head, HairStyle style, Material hairMat)
        {
            switch (style)
            {
                case HairStyle.ShortBlock:
                    MakeBlock("HairTop", head, new Vector3(0f, 0.50f, -0.02f), new Vector3(0.51f, 0.12f, 0.51f), hairMat);
                    MakeBlock("HairBack", head, new Vector3(0f, 0.34f, -0.23f), new Vector3(0.50f, 0.28f, 0.08f), hairMat);
                    break;
                case HairStyle.Spiky:
                    MakeBlock("HairBase", head, new Vector3(0f, 0.49f, 0f), new Vector3(0.50f, 0.10f, 0.50f), hairMat);
                    for (int i = -1; i <= 1; i++)
                    {
                        var spike = MakeBlock($"Spike_{i}", head, new Vector3(i * 0.15f, 0.58f, 0.05f), new Vector3(0.10f, 0.16f, 0.12f), hairMat);
                        spike.transform.localRotation = Quaternion.Euler(14f, 0f, -i * 10f);
                    }
                    break;
                case HairStyle.SidePart:
                    MakeBlock("HairTop", head, new Vector3(0.03f, 0.51f, 0f), new Vector3(0.52f, 0.12f, 0.51f), hairMat);
                    MakeBlock("HairSweep", head, new Vector3(0.10f, 0.43f, 0.23f), new Vector3(0.32f, 0.10f, 0.06f), hairMat);
                    break;
                case HairStyle.Long:
                    MakeBlock("HairTop", head, new Vector3(0f, 0.50f, -0.02f), new Vector3(0.52f, 0.12f, 0.52f), hairMat);
                    MakeBlock("HairBackLong", head, new Vector3(0f, 0.14f, -0.24f), new Vector3(0.50f, 0.62f, 0.10f), hairMat);
                    break;
                case HairStyle.Bald:
                    break;
            }
        }

        private void BuildAccessory(Transform head, Transform torso, AccessoryType acc, Material accentMat, Material darkMat, Material clothMat)
        {
            switch (acc)
            {
                case AccessoryType.Cap:
                    MakeBlock("CapCrown", head, new Vector3(0f, 0.54f, 0f), new Vector3(0.52f, 0.14f, 0.52f), accentMat);
                    MakeBlock("CapBrim", head, new Vector3(0f, 0.48f, 0.29f), new Vector3(0.46f, 0.05f, 0.24f), accentMat);
                    break;
                case AccessoryType.Turban:
                    // Stylized Rajasthani pagri/safa block wrap
                    var t1 = MakeBlock("TurbanBase", head, new Vector3(0f, 0.52f, 0f), new Vector3(0.58f, 0.20f, 0.58f), accentMat);
                    t1.transform.localRotation = Quaternion.Euler(0f, 0f, -5f);
                    MakeBlock("TurbanTop", head, new Vector3(0.02f, 0.64f, -0.02f), new Vector3(0.46f, 0.12f, 0.46f), clothMat);
                    MakeBlock("TurbanTail", head, new Vector3(-0.22f, 0.25f, -0.27f), new Vector3(0.12f, 0.42f, 0.06f), accentMat);
                    break;
                case AccessoryType.Sunglasses:
                    MakeBlock("ShadesL", head, new Vector3(-0.12f, 0.28f, 0.26f), new Vector3(0.18f, 0.10f, 0.04f), darkMat);
                    MakeBlock("ShadesR", head, new Vector3(0.12f, 0.28f, 0.26f), new Vector3(0.18f, 0.10f, 0.04f), darkMat);
                    MakeBlock("ShadesBridge", head, new Vector3(0f, 0.30f, 0.26f), new Vector3(0.09f, 0.03f, 0.04f), accentMat);
                    break;
                case AccessoryType.Backpack:
                    MakeBlock("PackMain", torso, new Vector3(0f, 0.34f, -0.26f), new Vector3(0.42f, 0.46f, 0.20f), accentMat);
                    MakeBlock("PackPocket", torso, new Vector3(0f, 0.22f, -0.37f), new Vector3(0.32f, 0.20f, 0.06f), darkMat);
                    break;
            }
        }

        private Transform CreateLimb(string name, Transform parent, Vector3 pivotPos, Vector3 mainSize,
            Material mainMat, Material endMat, Vector3 endSize, float endOffsetY)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotPos;

            MakeBlock(name + "_Upper", pivot, new Vector3(0f, -mainSize.y * 0.5f, 0f), mainSize, mainMat);
            MakeBlock(name + "_End", pivot, new Vector3(0f, endOffsetY, 0.02f), endSize, endMat);
            return pivot;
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
