using UnityEngine;
using VIPProject.Core.GameManager;
using VIPProject.Items;
[RequireComponent (typeof(ItemPickup))]
public class EndTrophy : MonoBehaviour
{
	private ItemPickup pickup;
	private void Start()
	{
		pickup = GetComponent<ItemPickup>();
		pickup.SetLabel("Trophy");
		pickup.PickedUp += _ => OnPickUp();
	}
	private void OnPickUp()
    {
		GameManager.DestroyInstanceLoadIntoTitle();
    }
}
