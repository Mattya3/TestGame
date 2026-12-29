using System.Collections.ObjectModel;
using UnityEngine;

public interface IPlayerPrefabsSpecifier
{
    int PlayersCount { get; }
    ReadOnlyCollection<GameObject> GetPlayerPrefabs();
}
