using System;
using System.Collections.Generic;
using System.Reflection;
using TramChanh.App.People;
using TramChanh.Core;
using TramChanh.Effects;
using TramChanh.Props;
using UnityEngine;

namespace TramChanh.App
{
    /// <summary>
    /// Presentation demo hotkeys (F5-F9) wired at runtime by <see cref="TramChanhMainBootstrap"/>
    /// to showcase weather/particles, night events, animal AI labels, joint/debris physics, and day summary/shop.
    /// </summary>
    public sealed class PresentationDemoHotkeys : MonoBehaviour
    {
        private static readonly NightEvent[] NightCycle =
        {
            NightEvent.Clear,
            NightEvent.Rain,
            NightEvent.HotNight,
            NightEvent.PowerCut,
            NightEvent.Festival,
            NightEvent.Inspector,
        };

        private NightEffectsController _fx;
        private StreetAnimalContext _animals;
        private DiscardedPropSpawner _debris;
        private IReadOnlyList<HangingSwayDriver> _hangingDrivers;
        private Transform _stallRoot;
        private Action<string> _notify;
        private Func<NightEvent, string> _applyNightEvent;
        private Action _triggerDaySummary;

        private bool _rainForced;
        private NightEvent _currentNight = NightEvent.Clear;

        private bool _inputBound;
        private PropertyInfo _currentKeyboardProp;
        private PropertyInfo _f5Prop;
        private PropertyInfo _f6Prop;
        private PropertyInfo _f7Prop;
        private PropertyInfo _f8Prop;
        private PropertyInfo _f9Prop;
        private PropertyInfo _wasPressedProp;

        public void Initialize(
            NightEffectsController fx,
            StreetAnimalContext animals,
            DiscardedPropSpawner debris,
            IReadOnlyList<HangingSwayDriver> hangingDrivers,
            Transform stallRoot,
            Action<string> notify,
            Func<NightEvent, string> cycleNightEvent,
            Action triggerDaySummary,
            NightEvent initialNight = NightEvent.Clear)
        {
            _fx = fx;
            _animals = animals;
            _debris = debris;
            _hangingDrivers = hangingDrivers;
            _stallRoot = stallRoot;
            _notify = notify;
            _applyNightEvent = cycleNightEvent;
            _triggerDaySummary = triggerDaySummary;
            _currentNight = initialNight;
        }

        private void Awake()
        {
            BindKeyboardInput();
        }

        private void Update()
        {
            if (!_inputBound)
            {
                BindKeyboardInput();
            }

            object keyboard = _currentKeyboardProp != null ? _currentKeyboardProp.GetValue(null, null) : null;
            if (keyboard == null)
            {
                return;
            }

            if (WasPressed(keyboard, _f5Prop))
            {
                ToggleRain();
            }
            else if (WasPressed(keyboard, _f6Prop))
            {
                CycleNightEvent();
            }
            else if (WasPressed(keyboard, _f7Prop))
            {
                ToggleAnimalLabels();
            }
            else if (WasPressed(keyboard, _f8Prop))
            {
                TriggerPhysicsDemo();
            }
            else if (WasPressed(keyboard, _f9Prop))
            {
                TriggerDaySummary();
            }
        }

        private void ToggleRain()
        {
            _rainForced = !_rainForced;
            if (_fx != null)
            {
                _fx.SetForceRain(_rainForced);
            }
            Notify(_rainForced ? "Demo Bài 7: Mưa + Tia nước BẬT" : "Demo Bài 7: Mưa + Tia nước TẮT");
        }

        private void CycleNightEvent()
        {
            int currentIndex = Array.IndexOf(NightCycle, _currentNight);
            int nextIndex = currentIndex < 0 ? 0 : (currentIndex + 1) % NightCycle.Length;
            _currentNight = NightCycle[nextIndex];
            string message = _applyNightEvent != null ? _applyNightEvent(_currentNight) : NightPlan.Name(_currentNight);
            Notify(message);
        }

        private void ToggleAnimalLabels()
        {
            if (_animals == null)
            {
                Notify("Demo Bài 8: Chưa có động vật đường phố");
                return;
            }
            _animals.ShowStateLabels = !_animals.ShowStateLabels;
            Notify(_animals.ShowStateLabels ? "Demo Bài 8: Nhãn AI Động vật BẬT" : "Demo Bài 8: Nhãn AI Động vật TẮT");
        }

        private void TriggerPhysicsDemo()
        {
            if (_hangingDrivers != null && _stallRoot != null)
            {
                for (int i = 0; i < _hangingDrivers.Count; i++)
                {
                    HangingSwayDriver driver = _hangingDrivers[i];
                    if (driver != null)
                    {
                        driver.Nudge(_stallRoot.right, 4.5f);
                    }
                }
            }

            if (_debris != null && _stallRoot != null)
            {
                GameObject tempCup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tempCup.transform.localScale = new Vector3(0.08f, 0.06f, 0.08f);
                Collider col = tempCup.GetComponent<Collider>();
                if (col != null)
                {
                    col.enabled = false;
                }
                _debris.SpawnCopyOf(
                    tempCup,
                    _stallRoot.TransformPoint(new Vector3(0.25f, 1.35f, 0.55f)),
                    Quaternion.identity,
                    (_stallRoot.forward + _stallRoot.right * 0.25f) * 2.2f);
                Destroy(tempCup);
            }

            Notify("Demo Bài 4 & 6: Lắc Hinge/Spring Joint + Rác vật lý");
        }

        private void TriggerDaySummary()
        {
            if (_triggerDaySummary != null)
            {
                _triggerDaySummary.Invoke();
            }
            Notify("Demo Bài 5: Mở Tổng kết ngày → Cửa hàng Kéo-Thả");
        }

        private void Notify(string message)
        {
            if (_notify != null && !string.IsNullOrEmpty(message))
            {
                _notify.Invoke(message);
            }
        }

        private void BindKeyboardInput()
        {
            _inputBound = true;
            // TramChanh.App.asmdef does not reference Unity.InputSystem directly; bind Keyboard.current via cached reflection.
            Type keyboardType = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
            if (keyboardType == null)
            {
                return;
            }
            _currentKeyboardProp = keyboardType.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
            _f5Prop = keyboardType.GetProperty("f5Key", BindingFlags.Public | BindingFlags.Instance);
            _f6Prop = keyboardType.GetProperty("f6Key", BindingFlags.Public | BindingFlags.Instance);
            _f7Prop = keyboardType.GetProperty("f7Key", BindingFlags.Public | BindingFlags.Instance);
            _f8Prop = keyboardType.GetProperty("f8Key", BindingFlags.Public | BindingFlags.Instance);
            _f9Prop = keyboardType.GetProperty("f9Key", BindingFlags.Public | BindingFlags.Instance);
            if (_f5Prop != null)
            {
                _wasPressedProp = _f5Prop.PropertyType.GetProperty("wasPressedThisFrame", BindingFlags.Public | BindingFlags.Instance);
            }
        }

        private bool WasPressed(object keyboard, PropertyInfo keyProp)
        {
            if (keyProp == null || _wasPressedProp == null)
            {
                return false;
            }
            object keyControl = keyProp.GetValue(keyboard, null);
            if (keyControl == null)
            {
                return false;
            }
            object pressed = _wasPressedProp.GetValue(keyControl, null);
            return pressed is bool value && value;
        }
    }
}
