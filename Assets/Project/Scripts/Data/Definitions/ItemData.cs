using UnityEngine;

namespace TroUble.Data {
    /// <summary>A pick-up-able item: snack, phone, console, car keys.</summary>
    [CreateAssetMenu( menuName = "TroUble/Data/Item" )]
    public class ItemData : ScriptableObject {
        [field: SerializeField] public string Id { get; private set; }
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public Sprite Icon { get; private set; }
        [field: Tooltip( "A parent who sees it in your hand catches you. In a pocket or a stash it's out of sight." )]
        [field: SerializeField] public bool IsContraband { get; private set; }
        [field: Tooltip( "Fits in a pocket (a cookie, keys, a phone). A trash bag doesn't." )]
        [field: SerializeField] public bool Small { get; private set; }
        [field: Tooltip( "Melts in a pocket: now and then it leaves chocolate on your pants." )]
        [field: SerializeField] public bool Smears { get; private set; }
        [field: Tooltip( "Gone by morning if still carried (a trash bag that never made it out)." )]
        [field: SerializeField] public bool ClearsOvernight { get; private set; }
        [field: SerializeField] public float HungerRelief { get; private set; }
        [field: SerializeField] public float BoredomRelief { get; private set; }
    }
}
