using TMPro;
using UnityEngine;

public sealed class BuildSiteView : MonoBehaviour
{
    [SerializeField] private BuildSite _buildSite;
    [SerializeField] private TMP_Text _text;

    private void OnEnable()
    {
        _buildSite.Changed += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        bool working = _buildSite.State == BuildSiteState.Building || _buildSite.State == BuildSiteState.Upgrading;
        _text.gameObject.SetActive(working);
        if (_buildSite.State == BuildSiteState.Building)
            _text.text = $"СБОРКА: {_buildSite.PaidScrap}/{_buildSite.BuildCost}";
        else if (_buildSite.State == BuildSiteState.Upgrading)
            _text.text = $"УЛУЧШЕНИЕ: {_buildSite.UpgradePaid}/{_buildSite.UpgradeCost}";
    }

    private void OnDisable()
    {
        _buildSite.Changed -= Refresh;
    }
}
