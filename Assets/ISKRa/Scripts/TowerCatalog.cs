using UnityEngine;

[CreateAssetMenu(menuName = "ISKRa/Building/Tower Catalog")]
public sealed class TowerCatalog : ScriptableObject
{
    [SerializeField] private TowerDefinition[] _towers;
    public TowerDefinition[] Towers => _towers;
}
