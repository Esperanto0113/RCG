using System;
using UnityEngine;
using UnityEngine.UI;

namespace CleaningLoading
{
    // Builds layered UI from independent assets. Never uses a screenshot as a progress animation.
    public sealed class CleaningLoadingView : MonoBehaviour
    {
        public CanvasGroup Group { get; private set; }
        public float Progress { get; private set; }
        public bool IsComplete { get; private set; }
        public string Tip => tip != null ? tip.text : "";
        public string Status => status != null ? status.text : "";
        public RectTransform Cleaner => cleaner;
        public RectTransform FillClip => fillClip;
        RectTransform safe, artwork, fillClip, cleaner;
        Image cleanerImage;
        Text percent, status, tip;
        static readonly System.Random tipRandom = new System.Random();
        static string previousTip;
        Sprite[] sweep;
        Sprite complete;
        Rect previousSafe;
        int previousWidth, previousHeight;
        const float InnerWidth = 799f;

        public void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(941, 1672);
            scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Group = gameObject.AddComponent<CanvasGroup>();
            var blocker = MakeRect("Input Blocker", transform);
            Stretch(blocker);
            var shade = blocker.gameObject.AddComponent<Image>();
            shade.color = new Color(.045f, .055f, .04f, 1);
            shade.raycastTarget = true;
            safe = MakeRect("Safe Area", transform);
            artwork = MakeRect("Portrait Artwork", safe);
            artwork.anchorMin = artwork.anchorMax = artwork.pivot = Vector2.one * .5f;
            artwork.sizeDelta = new Vector2(941, 1672);
            ImageAt("Background", artwork, "Background", 0, 0, 941, 1672);
            ImageAt("Dirty Floor", artwork, "DirtyFloor", 72, 1119, InnerWidth, 42);
            fillClip = At("Clean Reveal Mask", artwork, 72, 1119, 0, 42);
            fillClip.gameObject.AddComponent<RectMask2D>();
            ImageAt("Clean Floor", fillClip, "CleanFloor", 0, 0, InnerWidth, 42);
            BuildFrame();
            cleaner = MakeRect("Cleaner", artwork);
            cleaner.anchorMin = cleaner.anchorMax = new Vector2(0, 1);
            cleaner.pivot = new Vector2(1, 0);
            cleaner.sizeDelta = new Vector2(260, 240);
            cleanerImage = cleaner.gameObject.AddComponent<Image>();
            cleanerImage.raycastTarget = false;
            sweep = new[] { LoadSprite("Sweep0"), LoadSprite("Sweep1"), LoadSprite("Sweep2") };
            complete = LoadSprite("Complete");
            percent = TextAt("Percent", 70, 1200, 801, 70, 66);
            status = TextAt("Status", 45, 1275, 851, 68, 42);
            BuildTip();
            SetProgress(0, false);
            Canvas.ForceUpdateCanvases();
            Layout();
        }
        void BuildTip()
        {
            // Cover the baked lettering with an opaque UI inset, preserving the original pixel border.
            Solid("Tip Inset", 158, 1378, 625, 100, new Color32(35, 42, 26, 255));
            Solid("Tip Divider", 351, 1396, 4, 65, new Color32(110, 115, 70, 255));
            var label = TextAt("Tip Label", 183, 1393, 148, 70, 34);
            label.text = "TIP!";
            label.color = new Color32(255, 218, 64, 255);
            tip = TextAt("Random Tip", 385, 1389, 372, 78, 27);
            tip.alignment = TextAnchor.MiddleLeft;
            tip.supportRichText = false;
            tip.resizeTextForBestFit = true;
            tip.resizeTextMinSize = 18;
            tip.resizeTextMaxSize = 27;
            tip.verticalOverflow = VerticalWrapMode.Truncate;
            tip.text = PickTip();
        }
        static string PickTip()
        {
            var source = Resources.Load<TextAsset>("CleaningLoading/LoadingTips");
            var choices = new System.Collections.Generic.List<string>();
            if (source != null)
                foreach (var line in source.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var value = line.Trim();
                    if (value.Length > 0 && !value.StartsWith("#") && !choices.Contains(value)) choices.Add(value);
                }
            if (choices.Count == 0) choices.Add("청소가 끝나면 새로운 하루가 시작돼요.");
            if (choices.Count > 1) choices.Remove(previousTip);
            previousTip = choices[tipRandom.Next(choices.Count)];
            return previousTip;
        }
        void BuildFrame()
        {
            // Rebuild the reference border as pixel UI so no baked broom/sparkle remnants remain.
            Ring(56,1105,831,74,5,new Color32(26,33,21,255));
            Ring(61,1110,821,64,5,new Color32(222,221,156,255));
            Ring(66,1115,811,54,4,new Color32(102,115,66,255));
            Ring(70,1119,803,46,2,new Color32(244,237,180,255));
            Solid("Left Foot",137,1168,12,12,new Color32(81,66,37,255));
            Solid("Right Foot",795,1168,12,12,new Color32(81,66,37,255));
        }
        void Ring(float x,float y,float w,float h,float n,Color c)
        {
            Solid("Top Edge",x+n,y,w-2*n,n,c); Solid("Bottom Edge",x+n,y+h-n,w-2*n,n,c);
            Solid("Left Edge",x,y+n,n,h-2*n,c); Solid("Right Edge",x+w-n,y+n,n,h-2*n,c);
        }
        void Solid(string name,float x,float y,float w,float h,Color c)
        {
            var image=At(name,artwork,x,y,w,h).gameObject.AddComponent<Image>();
            image.color=c;image.raycastTarget=false;
        }
        public void ShowFailure(string message, Action retry)
        {
            percent.text="로딩 실패";
            status.text="잠시 후 다시 시도해 주세요.";
            Solid("Error Panel",80,710,781,340,new Color32(28,34,23,247));
            var detail=TextAt("Error Detail",110,730,721,180,30);
            detail.text=message;detail.verticalOverflow=VerticalWrapMode.Truncate;
            if(retry!=null)
            {
                var rect=At("Retry",artwork,300,940,341,78);
                var image=rect.gameObject.AddComponent<Image>();image.color=new Color32(105,125,71,255);
                var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>retry());
                var text=TextAt("Retry Label",300,940,341,78,38);text.text="다시 시도";
            }
        }
        static Sprite LoadSprite(string name)
        {
            var result = Resources.Load<Sprite>("CleaningLoading/" + name);
            if (result == null) throw new InvalidOperationException("Missing sprite: CleaningLoading/" + name);
            return result;
        }
        static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }
        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
        static RectTransform At(string name, Transform parent, float x, float y, float w, float h)
        {
            var r = MakeRect(name, parent);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
            return r;
        }
        static Image ImageAt(string name, Transform parent, string resource, float x, float y, float w, float h)
        {
            var image = At(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(resource); image.raycastTarget = false;
            return image;
        }
        Text TextAt(string name, float x, float y, float w, float h, int size)
        {
            var text = At(name, artwork, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = Resources.Load<Font>("CleaningLoading/NeoDunggeunmo");
            if (text.font == null) throw new InvalidOperationException("Korean font missing");
            text.fontSize = size;
            text.color = new Color32(249, 244, 193, 255);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
        public void SetProgress(float value, bool finished)
        {
            Progress = Mathf.Clamp01(value);
            IsComplete = finished && Progress >= .9999f;
            fillClip.sizeDelta = new Vector2(InnerWidth * Progress, 42);
            // Clamp only at the very start to keep the entire sprite on a phone screen.
            cleaner.anchoredPosition = new Vector2(Mathf.Clamp(72 + InnerWidth * Progress, 220, 871), -1111);
            percent.text = (IsComplete ? 100 : Mathf.Min(99, Mathf.FloorToInt(Progress * 100))) + "%";
            status.text = IsComplete ? "청소 완료!" : "구석구석 청소하는 중…";
            Animate();
        }
        public void SetStatus(string text) { status.text = text; }
        void Animate()
        {
            cleanerImage.sprite = IsComplete ? complete : sweep[(int)(Time.unscaledTime * 6) % sweep.Length];
        }
        void Update() { if (cleanerImage != null) Animate(); }
        void LateUpdate()
        {
            if (safe != null && (previousSafe != Screen.safeArea || previousWidth != Screen.width || previousHeight != Screen.height)) Layout();
        }
        void Layout()
        {
            previousWidth = Screen.width; previousHeight = Screen.height; previousSafe = Screen.safeArea;
            if (previousWidth < 1 || previousHeight < 1) return;
            safe.anchorMin = new Vector2(previousSafe.xMin / previousWidth, previousSafe.yMin / previousHeight);
            safe.anchorMax = new Vector2(previousSafe.xMax / previousWidth, previousSafe.yMax / previousHeight);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            float s = Mathf.Min(safe.rect.width / 941f, safe.rect.height / 1672f);
            artwork.localScale = Vector3.one * s;
        }
    }
}
