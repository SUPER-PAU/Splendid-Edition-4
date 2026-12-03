using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	public class StarterAssetsInputs : MonoBehaviour
	{
		[Header("Character Input Values")]
		public Vector2 move;
		public Vector2 look;
		public bool jump;
		public bool sprint;
		public bool aim;
		public bool shoot;
		public bool reload;
		public bool roll;
		public bool switchWeapons;
		public bool useAbility1;
		public bool useAbility2;
		public bool useAbility3;
		public bool useAbility4;
		public bool interact;

		[Header("Movement Settings")]
		public bool analogMovement;

		[Header("Mouse Cursor Settings")]
		public bool cursorLocked = true;
		public bool cursorInputForLook = true;

#if ENABLE_INPUT_SYSTEM
		public void OnMove(InputValue value)
		{
			MoveInput(value.Get<Vector2>());
		}

		public void OnLook(InputValue value)
		{
			if(cursorInputForLook)
			{
				LookInput(value.Get<Vector2>());
			}
		}

		public void OnJump(InputValue value)
		{
			JumpInput(value.isPressed);
		}
		
		public void OnReload(InputValue value)
		{
			ReloadInput(value.isPressed);
		}
		
		public void OnSwitchWeapon(InputValue value)
		{
			SwitchWeapons(value.isPressed);
		}

		public void OnUseAbility1(InputValue value)
		{
			UseAbility1(value.isPressed);
		}
		
		public void OnUseAbility2(InputValue value)
		{
			UseAbility2(value.isPressed);
		}
		public void OnUseAbility3(InputValue value)
		{
			UseAbility3(value.isPressed);
		}

		public void OnUseAbility4(InputValue value)
		{
			UseAbility4(value.isPressed);
		}
		
		public void OnShoot(InputValue value)
		{
			ShootInput(value.isPressed);
		}

		public void OnSprint(InputValue value)
		{
			SprintInput(value.isPressed);
		}
		
		public void OnAim(InputValue value)
		{
			AimInput(value.isPressed);
		}

		public void OnRoll(InputValue value)
		{
			RollInput(true);
		}

		public void OnInteract(InputValue value)
		{
			InteractInput(value.isPressed);
		}
		
#endif
		
		public void MoveInput(Vector2 newMoveDirection)
		{
			move = newMoveDirection;
		} 

		public void LookInput(Vector2 newLookDirection)
		{
			look = newLookDirection;
		}

		public void JumpInput(bool newJumpState)
		{
			jump = newJumpState;
		}
		public void ReloadInput(bool newReloadState)
		{
			reload = newReloadState;
		}

		public void SwitchWeapons(bool newSwitchWeaponsState)
		{
			switchWeapons = newSwitchWeaponsState;
		}

		public void RollInput(bool value)
		{
			roll = value;
		}
		
		public void UseAbility1(bool newUseAbility1State)
		{
			useAbility1 = newUseAbility1State;
		}

		public void UseAbility2(bool newUseAbility2State)
		{
			useAbility2 = newUseAbility2State;
		}

		public void UseAbility3(bool newUseAbility3State)
		{
			useAbility3 = newUseAbility3State;
		}

		public void UseAbility4(bool newUseAbility4State)
		{
			useAbility4 = newUseAbility4State;
		}
		
		public void ShootInput(bool newShootState)
		{
			shoot = newShootState;
		}

		public void SprintInput(bool newSprintState)
		{
			sprint = newSprintState;
		}

		public void AimInput(bool newAimState)
		{
			aim = newAimState;
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			SetCursorState(hasFocus);
		}

		private void SetCursorState(bool newState)
		{
			Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
			// Cursor.visible = true;
		}
		
		public void InteractInput(bool value)
		{
			interact = value;
		}
	}
	
}