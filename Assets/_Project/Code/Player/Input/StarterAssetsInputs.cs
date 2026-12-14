using Deeploration.Player;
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
      // True only on the frame the button was pressed (rising edge)
		public bool jumpDown;
		public bool sprint;

		[Header("Movement Settings")]
		public bool analogMovement;

		[Header("Mouse Cursor Settings")]
		public bool cursorLocked = true;
		public bool cursorInputForLook = true;

		private void OnEnable() => GameCursor.Changed += OnCursorChanged;
		private void OnDisable() => GameCursor.Changed -= OnCursorChanged;

		// Un menu si apre o si chiude: quello che era premuto non deve restare attivo.
		private void OnCursorChanged()
		{
			move = Vector2.zero;
			look = Vector2.zero;
			jump = false;
			jumpDown = false;
			sprint = false;
#if ENABLE_INPUT_SYSTEM
			// Alla ripresa vale ciò che è già premuto: l'azione non manda un nuovo evento finché non cambia.
			if (GameCursor.IsFree || !TryGetComponent(out PlayerInput player) || player.actions == null) return;
			move = player.actions["Move"].ReadValue<Vector2>();
			sprint = player.actions["Sprint"].IsPressed();
#endif
		}

#if ENABLE_INPUT_SYSTEM
		public void OnMove(InputValue value)
		{
			if (!GameCursor.IsFree) MoveInput(value.Get<Vector2>());
		}

		public void OnLook(InputValue value)
		{
			if(cursorInputForLook && !GameCursor.IsFree)
			{
				LookInput(value.Get<Vector2>());
			}
		}

		public void OnJump(InputValue value)
		{
			if (!GameCursor.IsFree) JumpInput(value.isPressed);
		}

		public void OnSprint(InputValue value)
		{
			if (!GameCursor.IsFree) SprintInput(value.isPressed);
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
			// Detect rising edge: button pressed and wasn't pressed before
			if (newJumpState && !jump)
			{
				jumpDown = true;
			}

			// Reset jumpDown when key is released to clear pending jump intents
			if (!newJumpState)
			{
				jumpDown = false;
			}

			jump = newJumpState;
		}

		public void SprintInput(bool newSprintState)
		{
			sprint = newSprintState;
		}
		
		private void OnApplicationFocus(bool hasFocus)
		{
			if (cursorLocked) GameCursor.Apply();
			else SetCursorState(false);
		}

		private void SetCursorState(bool newState)
		{
			Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
		}
	}
	
}
