using UnityEngine;
using WildLens.Core;
using WildLens.Data;
using WildLens.Photography;

namespace WildLens.Wildlife
{
    /// <summary>
    /// "Away unless fair" (1.10): a basking animal (painted turtle, garter snake) is OUT, visible and photographable, only when its basking
    /// conditions hold (<see cref="WeatherHabits.awayUnlessFair"/>, decided by <see cref="WeatherHabitRules"/> from the hour and the weather and
    /// handed over by <see cref="WildlifeSchedule"/>), and otherwise simply is not there: under the water, under the rock. Like a flower that has
    /// not opened (small life appears the same way): no dive, no fade, no AI, and never a reaction to the player.
    ///
    /// Away means: renderers off, colliders off, <see cref="Photographable"/> off (its OnDisable removes it from the camera's targets, the framing
    /// assistant, the HUD's "raise the camera" prompt and the first-sighting check), <see cref="WildlifeAwareness"/> off (it is no longer in the
    /// shutter-noise list and cannot be startled), and the brain stopped (<see cref="AnimalAgent.Away"/>). The schedule keeps ticking, so it can return.
    /// Added by <see cref="WildlifeSpawner"/> only to species that have the habit; every other animal is untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public class AnimalRetreat : MonoBehaviour
    {
        /// <summary>It never had a wish from the schedule (no schedule or clock in the scene): after this long it comes out, so it is never lost for good.</summary>
        private const float FailSafeSeconds = 5f;
        private const float PollSeconds = 0.25f;
        /// <summary>A wish to go away waits for the animal to be Calm, but no longer than this.</summary>
        private const float MaxWaitSeconds = 15f;

        private AnimalAgent _agent;
        private WildlifeAwareness _awareness;
        private Photographable _photo;
        private Renderer[] _renderers;
        private bool[] _rendererWas;
        private Collider[] _colliders;
        private bool[] _colliderWas;

        private bool _begun, _away, _hasWish, _wantAway;
        private float _beganAt, _wishSince, _nextPoll;

        /// <summary>Whether the animal is away right now (not there to be seen).</summary>
        public bool IsAway => _away;

        /// <summary>
        /// Called once by the spawner after the animal is fully built. The animal starts away (so it is never seen for a frame it should not be);
        /// the schedule's first <see cref="Request"/> brings it out at once if it is basking weather.
        /// </summary>
        public void Begin(AnimalAgent agent)
        {
            if (_begun || agent == null) return;
            _begun = true;
            _agent = agent;
            _awareness = GetComponent<WildlifeAwareness>();
            _photo = GetComponent<Photographable>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _colliders = GetComponentsInChildren<Collider>(true);
            _rendererWas = new bool[_renderers.Length];
            _colliderWas = new bool[_colliders.Length];
            _beganAt = Time.time;
            Apply(true);
        }

        /// <summary>
        /// The schedule's wish (already staggered): the first one is applied at once; later ones are applied by the poll, going away only
        /// when the animal is Calm (or has waited a while), coming back whenever.
        /// </summary>
        public void Request(bool away)
        {
            if (!_begun) return;
            if (!_hasWish)
            {
                _hasWish = true;
                _wantAway = away;
                _wishSince = Time.time;
                if (away != _away) Apply(away);
                return;
            }
            if (away != _wantAway) { _wantAway = away; _wishSince = Time.time; }
        }

        private void Update()
        {
            if (!_begun || Time.time < _nextPoll) return;
            _nextPoll = Time.time + PollSeconds;

            if (!_hasWish)
            {
                if (_away && Time.time - _beganAt > FailSafeSeconds) Apply(false);
                return;
            }
            if (_wantAway == _away) return;
            if (_wantAway)
            {
                bool calm = _awareness == null || _awareness.State == AwarenessState.Calm;
                if (!calm && Time.time - _wishSince <= MaxWaitSeconds) return;
            }
            Apply(_wantAway);
        }

        private void Apply(bool away)
        {
            if (_agent == null) return;
            _away = away;
            if (away)
            {
                // Settle it first (nothing suspicious or mid-flight is carried under), then take it out of the world.
                if (_awareness != null) { _awareness.ResetCalm(); _awareness.enabled = false; }
                _agent.SetAway(true);
                SnapHome();
                if (_photo != null) _photo.enabled = false;
                for (int i = 0; i < _renderers.Length; i++)
                {
                    var r = _renderers[i];
                    if (r == null) continue;
                    _rendererWas[i] = r.enabled; // remembered: one that was off for another reason stays off when it comes back
                    r.enabled = false;
                }
                for (int i = 0; i < _colliders.Length; i++)
                {
                    var c = _colliders[i];
                    if (c == null) continue;
                    _colliderWas[i] = c.enabled;
                    c.enabled = false;
                }
            }
            else
            {
                SnapHome(); // it reappears at its log or its rock, wherever the schedule has put its home
                for (int i = 0; i < _renderers.Length; i++)
                {
                    var r = _renderers[i];
                    if (r != null) r.enabled = _rendererWas[i];
                }
                for (int i = 0; i < _colliders.Length; i++)
                {
                    var c = _colliders[i];
                    if (c != null) c.enabled = _colliderWas[i];
                }
                if (_awareness != null) { _awareness.ResetCalm(); _awareness.enabled = true; }
                _agent.SetAway(false);
                if (_photo != null) _photo.enabled = true;
            }
        }

        private void SnapHome()
        {
            Vector3 home = _agent.HomePosition;
            transform.position = TerrainUtil.Ground(home);
        }
    }
}
