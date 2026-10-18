// TutorialController: the five tutorial steps with a ticking checklist: (1) point at the glowing TEST button and press,
// (2) poke the green START dome, (3) grab the practice parcel, (4) drop or throw it into the grey practice bin,
// (5) the tip about straight-line motion on the belt versus gravity curves in the air, then on to Level 1.
using UnityEngine;

namespace SpeedParcelSort
{
    public class TutorialController : MonoBehaviour
    {
        public GameManager gm;
        public Transform practiceSpot;
        public SortBin practiceBin;

        public int Step { get; private set; }
        public bool Active { get; private set; }
        public Parcel PracticeParcel { get { return practice; } }

        public static readonly string[] Steps =
        {
            "Point at the glowing TEST button on the speed bar and pull the trigger (desktop: left-click it).",
            "Poke the green START dome on the pedestal with your finger (desktop: press Space or the START button).",
            "Grab the practice parcel on the small table (desktop: move the glove onto it and hold the left button).",
            "Drop or throw it into the grey practice bin (desktop: carry it over the bin and let go).",
            "On the belt, boxes move in a straight line at constant speed. In the air, gravity curves their path."
        };
        static readonly string[] Short = { "Point & press TEST", "Poke START", "Grab the parcel", "Drop it in the bin", "Read the tip" };

        Parcel practice;
        float respawnAt = -1f, fallTimer;

        public void Begin()
        {
            Active = true;
            Step = 0;
            if (gm.speedPanel) { gm.speedPanel.SetTestVisible(true, true); gm.speedPanel.Show(0.2f, false, true); }
            if (gm.startButton) { gm.startButton.lit = false; gm.startButton.glow = false; }
            if (gm.beltCenter)
            {
                gm.beltCenter.silentParcels = true;
                gm.beltCenter.colorSource = () => ParcelColor.Blue;
                gm.beltCenter.spawnEnabled = true;
                gm.beltCenter.SetSpeed(0.2f);
                gm.beltCenter.SetRunning(true);
                gm.beltCenter.Prefill();
            }
            SpawnPractice();
            Refresh();
        }

        public void End()
        {
            Active = false;
            if (practice && practice.state != ParcelState.Pooled && practice.pool) practice.pool.Return(practice);
            practice = null;
            if (gm.speedPanel) gm.speedPanel.SetTestVisible(false, false);
            if (gm.beltCenter) { gm.beltCenter.SetRunning(false); gm.beltCenter.Clear(); }
        }

        void SpawnPractice()
        {
            if (practice && practice.state != ParcelState.Pooled && practice.pool) practice.pool.Return(practice);
            practice = gm.pool.Get(ParcelColor.Blue);
            practice.practice = true;
            practice.silent = true;
            practice.state = ParcelState.Resting;
            practice.rb.isKinematic = false;
            practice.rb.useGravity = true;
            practice.transform.SetPositionAndRotation(practiceSpot.position, Quaternion.identity);
            practice.rb.position = practiceSpot.position;
            practice.rb.linearVelocity = Vector3.zero;
            practice.rb.angularVelocity = Vector3.zero;
            respawnAt = -1f;
            fallTimer = 0f;
        }

        void Refresh()
        {
            string body = "";
            for (int i = 0; i < Short.Length; i++)
                body += (i < Step ? "<color=#7EE39C>DONE</color> " : i == Step ? "<color=#FFC21A>NOW</color> " : "<color=#7F93C0>...</color> ") + (i + 1) + ". " + Short[i] + "\n";
            string title = "Step " + Mathf.Min(Step + 1, 5) + " of 5";
            gm.header.Show("TUTORIAL", gm.levels[0].themeColor, gm.levels[0].themeDark, title, Step < Steps.Length ? Steps[Step] : "", HeaderIcon.Checklist);
            gm.score.ShowText("CHECKLIST", body);
            if (Step < Steps.Length) gm.guide.Say(Steps[Step]);
            if (gm.speedPanel) gm.speedPanel.SetTestVisible(true, Step == 0);
            if (gm.startButton) { gm.startButton.glow = Step == 1 || Step == 4; gm.startButton.lit = Step == 1 || Step == 4; }
            if (Step == 4) gm.header.SetCard("Tip", Steps[4] + "\nPress START to continue to Level 1.");
        }

        void Advance()
        {
            Step++;
            if (AudioService.Instance) AudioService.UI(AudioService.Instance.chime, 0.7f);
            Refresh();
        }

        public void OnTestPressed() { if (Active && Step == 0) Advance(); }

        public void OnStartPressed()
        {
            if (!Active) return;
            if (Step == 1) Advance();
            else if (Step == 4) gm.Flow.Fire(FlowEvent.TutorialDone);
        }

        public void OnGrab(Parcel p) { if (Active && Step == 2 && p == practice) Advance(); }

        public void OnBin(SortBin bin, Parcel p)
        {
            if (p.counted) return;
            p.Resolve(ParcelState.Sorted, 0.6f);
            bin.Flash(new Color(0.85f, 0.9f, 1f));
            if (FeedbackFX.Instance) FeedbackFX.Instance.Sparks(bin.mouth ? bin.mouth.position : bin.transform.position, new Color(0.7f, 0.85f, 1f), 25);
            if (p == practice)
            {
                practice = null;
                if (Active && Step == 3) Advance();
                respawnAt = Time.time + 1.0f;
            }
        }

        public void OnPracticeDropped(Parcel p)
        {
            p.Resolve(ParcelState.Dropped, 0.2f);
            if (p == practice) { practice = null; respawnAt = Time.time + 0.6f; }
        }

        void Update()
        {
            if (!Active) return;
            if (respawnAt > 0f && Time.time >= respawnAt && Step < 4) SpawnPractice();
            if (practice && practice.state != ParcelState.Held && practice.transform.position.y < 0.35f)
            {
                fallTimer += Time.deltaTime;
                if (fallTimer > 1.0f) OnPracticeDropped(practice);
            }
            else fallTimer = 0f;
        }
    }
}