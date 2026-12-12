using UnityEngine;
using UnityEditor;
using System.Linq;
using Orasyon.Battle;

namespace Orasyon.EditorTools
{
    /// <summary>
    /// One-time tool to double all enemy damage values (mobs and bosses).
    /// </summary>
    public static class BuffEnemyDamage
    {
        [MenuItem("Tools/Orasyon/Buff All Enemy Damage x2")]
        public static void DoubleAllEnemyDamage()
        {
            if (!EditorUtility.DisplayDialog(
                "Buff Enemy Damage",
                "This will DOUBLE the damage of ALL enemy attacks (mobs and bosses).\n\n" +
                "This change affects:\n" +
                "- minDamage and maxDamage for all attacks\n" +
                "- attackDamage fallback values\n\n" +
                "This cannot be easily undone. Continue?",
                "Yes, Double All Damage",
                "Cancel"))
            {
                return;
            }

            // Find all CharacterDefinition assets
            string[] guids = AssetDatabase.FindAssets("t:CharacterDefinition", new[] { "Assets/Data/Characters" });
            
            int modifiedCount = 0;
            int attacksModified = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
                
                if (character == null) continue;
                
                // Skip the player character
                if (character.name.Contains("Albularyo") || character.displayName.Contains("Albularyo"))
                {
                    Debug.Log($"[BuffEnemyDamage] Skipping player: {character.displayName}");
                    continue;
                }

                bool modified = false;
                var so = new SerializedObject(character);
                
                // Double attackDamage (fallback for simple enemies)
                var attackDamageProp = so.FindProperty("attackDamage");
                if (attackDamageProp != null && attackDamageProp.intValue > 0)
                {
                    int oldValue = attackDamageProp.intValue;
                    attackDamageProp.intValue = oldValue * 2;
                    Debug.Log($"  [BuffEnemyDamage] {character.displayName}: attackDamage {oldValue} → {attackDamageProp.intValue}");
                    modified = true;
                }

                // Double all attack damage values
                var attacksArray = so.FindProperty("attacks");
                if (attacksArray != null && attacksArray.isArray)
                {
                    for (int i = 0; i < attacksArray.arraySize; i++)
                    {
                        var attack = attacksArray.GetArrayElementAtIndex(i);
                        var minDamageProp = attack.FindPropertyRelative("minDamage");
                        var maxDamageProp = attack.FindPropertyRelative("maxDamage");
                        var attackNameProp = attack.FindPropertyRelative("name");
                        
                        string attackName = attackNameProp != null ? attackNameProp.stringValue : $"Attack {i}";
                        
                        if (minDamageProp != null && maxDamageProp != null)
                        {
                            int oldMin = minDamageProp.intValue;
                            int oldMax = maxDamageProp.intValue;
                            
                            // Only double if there's actual damage (skip self-buffs where both are 0)
                            if (oldMin > 0 || oldMax > 0)
                            {
                                minDamageProp.intValue = oldMin * 2;
                                maxDamageProp.intValue = oldMax * 2;
                                
                                Debug.Log($"  [BuffEnemyDamage] {character.displayName} - {attackName}: {oldMin}-{oldMax} → {minDamageProp.intValue}-{maxDamageProp.intValue}");
                                attacksModified++;
                                modified = true;
                            }
                            else
                            {
                                Debug.Log($"  [BuffEnemyDamage] {character.displayName} - {attackName}: Skipped (self-buff, 0 damage)");
                            }
                        }
                    }
                }

                if (modified)
                {
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(character);
                    modifiedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[BuffEnemyDamage] ✅ COMPLETE! Modified {modifiedCount} enemies, {attacksModified} attacks doubled.");
            
            EditorUtility.DisplayDialog(
                "Buff Complete!",
                $"Successfully doubled enemy damage!\n\n" +
                $"Modified: {modifiedCount} enemies\n" +
                $"Attacks doubled: {attacksModified}\n\n" +
                "Check the Console for detailed changes.",
                "OK");
        }
    }
}
