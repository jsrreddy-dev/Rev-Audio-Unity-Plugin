using UnityEngine;
using UnityEngine.UIElements;

namespace RevAudio.Demo
{
    /// Drive one car with on-screen controls, or listen to eight cars passing by.
    [RequireComponent(typeof(UIDocument))]
    public class RevAudioDemo : MonoBehaviour
    {
        const int PassingCars = 8;
        const float RoadLength = 500; // metres each way

        public RevCarSound[] cars;

        RevEngine mine;
        readonly RevEngine[] passing = new RevEngine[PassingCars];
        readonly VisualElement[] dots = new VisualElement[PassingCars];
        readonly float[] along = new float[PassingCars];
        VisualElement drivePage, passPage;
        Button driveTab, passTab;
        Button[] carButtons;
        Label dial, hint;
        bool pedal, driving = true;

        static readonly Color Back = new Color(0.07f, 0.08f, 0.1f), Panel = new Color(0.14f, 0.16f, 0.2f), Accent = new Color(1, 0.42f, 0.15f);

        void Start()
        {
            mine = MakeCar("My car", cars[0]);
            mine.Placement = RevPlacement.AlwaysClose;
            mine.RpmSource = RevRpmSource.FromThrottle; // no physics here, so the engine revs itself
            for (int i = 0; i < PassingCars; i++)
            {
                passing[i] = MakeCar("Passing car " + (i + 1), cars[i % cars.Length]);
                passing[i].RpmSource = RevRpmSource.EstimateFromSpeed;
                passing[i].TopSpeed = 85;
                along[i] = -RoadLength + i * 2 * RoadLength / PassingCars;
            }
            BuildScreen(GetComponent<UIDocument>().rootVisualElement);
            Choose(0);
            Show(true);
        }

        RevEngine MakeCar(string title, RevCarSound sound)
        {
            var g = new GameObject(title);
            g.SetActive(false);
            g.transform.SetParent(transform);
            var engine = g.AddComponent<RevEngine>();
            engine.Sound = sound;
            return engine;
        }

        void Update()
        {
            if (driving)
            {
                mine.Throttle = pedal ? 1 : 0;
                // A rough road speed from the gear, just for the wind noise.
                mine.Speed = 80 * mine.Rpm / mine.Sound.redline * mine.Gear / mine.GearCount;
                dial.text = $"{Mathf.Round(mine.Rpm / 10) * 10:0} RPM\nGear {mine.Gear} of {mine.GearCount}";
                return;
            }
            for (int i = 0; i < PassingCars; i++)
            {
                // Brakes and accelerates, so each car also changes gear on the way.
                float wave = Mathf.Sin(Time.time * (0.35f + i * 0.04f) + i), speed = 55 + 22 * wave;
                along[i] += speed * Time.deltaTime;
                if (along[i] > RoadLength) along[i] -= 2 * RoadLength;
                passing[i].Speed = speed;
                passing[i].Throttle = Mathf.Cos(Time.time * (0.35f + i * 0.04f) + i) > 0 ? 1 : 0;
                passing[i].transform.position = new Vector3(along[i], 0, 8 + i % 4 * 3);
                dots[i].style.left = Length.Percent((along[i] / RoadLength + 1) * 48);
            }
        }

        void Choose(int car)
        {
            mine.Sound = cars[car];
            for (int i = 0; i < carButtons.Length; i++) Mark(carButtons[i], i == car);
        }

        void Show(bool drive)
        {
            driving = drive;
            pedal = false;
            mine.gameObject.SetActive(drive);
            foreach (var car in passing) car.gameObject.SetActive(!drive);
            drivePage.style.display = drive ? DisplayStyle.Flex : DisplayStyle.None;
            passPage.style.display = drive ? DisplayStyle.None : DisplayStyle.Flex;
            Mark(driveTab, drive);
            Mark(passTab, !drive);
        }

        void BuildScreen(VisualElement root)
        {
            root.style.flexGrow = 1;
            root.style.backgroundColor = Back;
            var scroll = new ScrollView { style = { flexGrow = 1 } };
            root.Add(scroll);
            var page = new VisualElement { style = { width = Length.Percent(100), maxWidth = 720, alignSelf = Align.Center, paddingLeft = 16, paddingRight = 16, paddingTop = 16, paddingBottom = 24 } };
            scroll.Add(page);

            var title = Text("Rev Audio", 28);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            page.Add(title);
            hint = Text("Tap anywhere to start the sound.", 15);
            hint.style.display = Application.platform == RuntimePlatform.WebGLPlayer ? DisplayStyle.Flex : DisplayStyle.None;
            page.Add(hint);
            // Hidden but keeps its space, so buttons don't move away under the first tap.
            root.RegisterCallback<PointerDownEvent>(_ => hint.style.visibility = Visibility.Hidden, TrickleDown.TrickleDown);

            var tabs = Row(page);
            driveTab = Press(tabs, "Drive", () => Show(true));
            passTab = Press(tabs, "Eight cars passing", () => Show(false));

            drivePage = new VisualElement();
            page.Add(drivePage);
            var pick = Row(drivePage);
            carButtons = new Button[cars.Length];
            for (int i = 0; i < cars.Length; i++) { int car = i; carButtons[i] = Press(pick, cars[i].name, () => Choose(car)); }

            dial = Text("", 30);
            dial.style.unityTextAlign = TextAnchor.MiddleCenter;
            dial.style.marginTop = dial.style.marginBottom = 16;
            drivePage.Add(dial);

            var throttle = Press(Row(drivePage), "Hold for throttle", null);
            throttle.style.height = 88;
            throttle.clickable = null; // a plain hold, not a click
            throttle.RegisterCallback<PointerDownEvent>(e => { pedal = true; throttle.CapturePointer(e.pointerId); Mark(throttle, true); });
            throttle.RegisterCallback<PointerUpEvent>(e => { throttle.ReleasePointer(e.pointerId); Lift(throttle); });
            throttle.RegisterCallback<PointerCaptureOutEvent>(_ => Lift(throttle));

            var gears = Row(drivePage);
            Press(gears, "Gear down", () => mine.ShiftDown());
            Press(gears, "Gear up", () => mine.ShiftUp());

            passPage = new VisualElement();
            page.Add(passPage);
            passPage.Add(Text("You are standing in the middle of the road's edge. Headphones help.", 15));
            var road = new VisualElement { style = { height = 150, marginTop = 16, backgroundColor = Panel, borderTopLeftRadius = 8, borderTopRightRadius = 8, borderBottomLeftRadius = 8, borderBottomRightRadius = 8, overflow = Overflow.Hidden } };
            passPage.Add(road);
            for (int i = 0; i < PassingCars; i++)
            {
                dots[i] = new Label(cars[i % cars.Length].name) { style = { position = Position.Absolute, top = 8 + i % 4 * 28, backgroundColor = Accent, color = Color.black, fontSize = 12, paddingLeft = 6, paddingRight = 6, paddingTop = 3, paddingBottom = 3, borderTopRightRadius = 10, borderBottomRightRadius = 10 } };
                road.Add(dots[i]);
            }
            var you = Text("You", 14);
            you.style.position = Position.Absolute;
            you.style.bottom = 2;
            you.style.left = Length.Percent(47);
            road.Add(you);

            Adjust(page, "Distance", 0.35f, v => Each(e => e.Distance = v));
            Adjust(page, "Echo", 0.35f, v => Each(e => e.Echo = v));
            var random = new Toggle("Randomize") { value = true, style = { marginTop = 16, minHeight = 32 } };
            random.labelElement.style.color = Color.white;
            random.labelElement.style.fontSize = 16;
            random.RegisterValueChangedCallback(e => Each(x => x.Randomize = e.newValue));
            page.Add(random);
        }

        void Lift(Button throttle) { pedal = false; Mark(throttle, false); }

        void Each(System.Action<RevEngine> change)
        {
            change(mine);
            foreach (var car in passing) change(car);
        }

        static Label Text(string text, int size) =>
            new Label(text) { style = { color = Color.white, fontSize = size, whiteSpace = WhiteSpace.Normal, marginTop = 4 } };

        static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, marginTop = 12, marginLeft = -4, marginRight = -4 } };
            parent.Add(row);
            return row;
        }

        static Button Press(VisualElement row, string text, System.Action action)
        {
            var b = new Button(action) { text = text, style = { flexGrow = 1, minWidth = 90, height = 48, fontSize = 16, marginLeft = 4, marginRight = 4, marginTop = 4, marginBottom = 4, borderTopLeftRadius = 8, borderTopRightRadius = 8, borderBottomLeftRadius = 8, borderBottomRightRadius = 8 } };
            Mark(b, false);
            row.Add(b);
            return b;
        }

        static void Mark(Button b, bool on)
        {
            b.style.backgroundColor = on ? Accent : Panel;
            b.style.color = on ? Color.black : Color.white;
        }

        static void Adjust(VisualElement parent, string name, float value, System.Action<float> change)
        {
            var slider = new Slider(name, 0, 1) { value = value, style = { marginTop = 16, minHeight = 32 } };
            slider.labelElement.style.color = Color.white;
            slider.labelElement.style.fontSize = 16;
            slider.RegisterValueChangedCallback(e => change(e.newValue));
            parent.Add(slider);
        }
    }
}
