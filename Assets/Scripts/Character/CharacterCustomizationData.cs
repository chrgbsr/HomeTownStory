using System;

namespace HomeTownStory.Character
{
    public enum HairStyle
    {
        ShortBlock = 0,
        Spiky = 1,
        SidePart = 2,
        Long = 3,
        Bald = 4
    }

    public enum AccessoryType
    {
        None = 0,
        Cap = 1,
        Turban = 2,
        Sunglasses = 3,
        Backpack = 4
    }

    [Serializable]
    public class CharacterCustomizationData
    {
        public string characterName = "Hero";
        public int skinColorIndex = 2;
        public int hairStyleIndex = 0;
        public int hairColorIndex = 0;
        public int shirtColorIndex = 0;
        public int pantsColorIndex = 1;
        public int shoeColorIndex = 0;
        public int accessoryIndex = 0;
        public float bodyScale = 1.0f;

        public CharacterCustomizationData Clone()
        {
            return new CharacterCustomizationData
            {
                characterName = characterName,
                skinColorIndex = skinColorIndex,
                hairStyleIndex = hairStyleIndex,
                hairColorIndex = hairColorIndex,
                shirtColorIndex = shirtColorIndex,
                pantsColorIndex = pantsColorIndex,
                shoeColorIndex = shoeColorIndex,
                accessoryIndex = accessoryIndex,
                bodyScale = bodyScale
            };
        }

        public static CharacterCustomizationData CreatePreset(int presetIndex)
        {
            switch (presetIndex % 4)
            {
                case 0: // Marigold Explorer
                    return new CharacterCustomizationData
                    {
                        characterName = "Aarav",
                        skinColorIndex = 2, hairStyleIndex = 0, hairColorIndex = 0,
                        shirtColorIndex = 0, pantsColorIndex = 1, shoeColorIndex = 0,
                        accessoryIndex = 4, bodyScale = 1.0f
                    };
                case 1: // Royal Turban
                    return new CharacterCustomizationData
                    {
                        characterName = "Dev",
                        skinColorIndex = 3, hairStyleIndex = 4, hairColorIndex = 0,
                        shirtColorIndex = 7, pantsColorIndex = 2, shoeColorIndex = 1,
                        accessoryIndex = 2, bodyScale = 1.03f
                    };
                case 2: // Street Racer
                    return new CharacterCustomizationData
                    {
                        characterName = "Meera",
                        skinColorIndex = 1, hairStyleIndex = 3, hairColorIndex = 1,
                        shirtColorIndex = 6, pantsColorIndex = 8, shoeColorIndex = 3,
                        accessoryIndex = 3, bodyScale = 0.96f
                    };
                default: // Campus Rider
                    return new CharacterCustomizationData
                    {
                        characterName = "Rohan",
                        skinColorIndex = 2, hairStyleIndex = 1, hairColorIndex = 2,
                        shirtColorIndex = 4, pantsColorIndex = 1, shoeColorIndex = 2,
                        accessoryIndex = 1, bodyScale = 1.0f
                    };
            }
        }
    }
}
