using System.Text;
using UnityEngine;
using UnityEngine.UI;
using WildLens.Data;
using WildLens.Photography;

namespace WildLens.UI
{
    /// <summary>
    /// The print that comes out after each photograph.
    ///
    /// Ordinary shots: a small card slides in at the bottom-right (56 px margins) with the picture, species, quality and a hint.
    /// Excellent shots are treated as keepers: a larger print rises at the bottom-centre with a warm gold mat,
    /// a field-note caption (species · behaviour · focal length) and stays longer. Every print briefly "develops"
    /// from white, a small moment that makes the capture feel physical. All fades on its own.
    /// </summary>
    public class PhotoPreviewView
    {
        private const float FadeSeconds = 0.45f;
        private const float SlideSeconds = 0.25f;
        private const float DevelopSeconds = 0.5f;
        private static readonly Color Paper = new Color(0.96f, 0.95f, 0.91f, 1f);
        private static readonly Color KeeperMat = new Color(0.93f, 0.84f, 0.6f, 1f);

        private readonly RectTransform _card, _parent;
        private readonly Image _cardImage;
        private readonly CanvasGroup _group;
        private readonly RectTransform _frame;
        private readonly RawImage _photo;
        private readonly Image _developWash;
        private readonly AspectRatioFitter _fitter;
        private readonly Text _caption;
        private readonly Text _stamp;

        private Vector2 _restPos, _offset;
        private float _restTilt;
        private float _showSeconds;
        private float _age = float.MaxValue;
        private bool _keeper;
        private bool _raised;       // the camera is up: the keeper print goes to the bottom-right corner instead of covering the picture (1.11.1)
        private bool _laidOutRaised;

        /// <summary>The keeper print (bottom-centre) is on screen: the prompts stand aside while it is.</summary>
        public bool KeeperUp => _keeper && _age != float.MaxValue;

        public PhotoPreviewView(RectTransform parent)
        {
            _parent = parent;
            _cardImage = UIFactory.CreateImage("Photo Print", parent, Paper);
            _card = _cardImage.rectTransform;
            _group = _cardImage.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            // Prints sit on the screen like paper: a soft drop shadow and a slight tilt.
            var shadow = _cardImage.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
            shadow.effectDistance = new Vector2(5f, -7f);

            var frame = UIFactory.CreateImage("Photo Area", _card, new Color(0.08f, 0.08f, 0.08f, 1f));
            _frame = frame.rectTransform;
            _photo = UIFactory.CreateRawImage("Photo", _frame);
            UIFactory.Stretch(_photo.rectTransform);
            _fitter = _photo.gameObject.AddComponent<AspectRatioFitter>();
            _fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _fitter.aspectRatio = 16f / 9f;
            _developWash = UIFactory.CreateImage("Develop", _frame, Color.white);
            UIFactory.Stretch(_developWash.rectTransform);

            _caption = UIFactory.CreateText("Caption", _card, "", 21, UIFactory.Ink, TextAnchor.UpperLeft);
            _caption.lineSpacing = 1.05f;
            _stamp = UIFactory.CreateText("Keeper", _card, "KEEPER", 18, new Color(0.55f, 0.36f, 0.06f), TextAnchor.UpperRight, FontStyle.Bold);
        }

        /// <summary>
        /// Told every frame whether the camera is raised. A keeper print that is up when the camera goes up (or down) moves to the matching place;
        /// nothing else about it changes.
        /// </summary>
        public void SetCameraRaised(bool raised)
        {
            if (raised == _raised) return;
            _raised = raised;
            if (_keeper && _age != float.MaxValue && _laidOutRaised != raised) Layout(true);
        }

        public void Show(PhotoResult result)
        {
            _photo.texture = result.thumbnail;
            if (result.thumbnail != null) _fitter.aspectRatio = result.thumbnail.width / (float)result.thumbnail.height;

            bool keeper = false;
            if (result.identifications != null)
                foreach (var id in result.identifications)
                    if (PhotoQualityEvaluator.Parse(id.subject.quality) == PhotoQuality.Excellent) keeper = true;
            Layout(keeper);

            var sb = new StringBuilder();
            if (result.identifications == null || result.identifications.Count == 0)
            {
                sb.Append("<i>No wildlife identified</i>");
                string reason = PhotoAnalyzer.Describe(result.nearMiss);
                if (!string.IsNullOrEmpty(reason)) sb.Append("\n<size=16><color=#6B6458>").Append(reason).Append("</color></size>");
            }
            else
            {
                int shown = 0;
                foreach (var id in result.identifications)
                {
                    if (shown++ >= (keeper ? 2 : 3)) break;
                    var q = PhotoQualityEvaluator.Parse(id.subject.quality);
                    sb.Append("<b>").Append(id.species.displayName).Append("</b>  <color=#")
                      .Append(ColorUtility.ToHtmlStringRGB(QualityColor(q))).Append('>').Append(id.subject.quality).Append("</color>");
                    if (id.isNewSpecies) sb.Append("  <color=#3E7A2E><size=17>new</size></color>");
                    else if (id.isFirstPhoto) sb.Append("  <color=#3E7A2E><size=17>first photo</size></color>");
                    else if (id.isNewBest) sb.Append("  <color=#3E7A2E><size=17>new best</size></color>");
                    if (keeper && q == PhotoQuality.Excellent)
                    {
                        // Field-note caption: what it was doing and how it was taken.
                        sb.Append("\n<size=17><i>").Append(id.species.scientificName).Append("</i> · ")
                          .Append(PhotoAnalyzer.DescribeActivity(id.subject.activity));
                        if (result.record != null && result.record.focalLength > 0f)
                            sb.Append(" · ").Append(Mathf.RoundToInt(result.record.focalLength)).Append(" mm");
                        sb.Append("</size>");
                    }
                    else if (!string.IsNullOrEmpty(id.subject.hint))
                        sb.Append("\n<size=16><color=#6B6458>").Append(id.subject.hint).Append("</color></size>");
                    sb.Append('\n');
                }
            }
            _caption.text = sb.ToString().TrimEnd('\n');
            _age = 0f;
        }

        private void Layout(bool keeper)
        {
            _keeper = keeper;
            _stamp.enabled = keeper;
            _card.localScale = Vector3.one;
            _cardImage.color = keeper ? KeeperMat : Paper;
            _laidOutRaised = _raised;
            if (keeper && _raised)
            {
                // 1.11.1: with the camera up the keeper print sits at the bottom-RIGHT, where an ordinary print would, so the animal stays in view. Its right edge is
                // 136 px in from the canvas edge (clear of the right corner bracket, which reaches 120 px in, and level with the viewfinder's focal readout) and its
                // bottom 92 px up (above the data row, whose top is at 77 px). At scale 0.7 it is 392 x 301 px: it spans x 1392..1784 and y 92..393 on a 1920 x 1080
                // canvas, and the same corner on 1821 x 1138, 2200 x 943 (top 393 px against a frame centre at 471, the lower focus marks reaching 28 px below it)
                // and 1663 x 1247. The scale shrinks only if a canvas is shorter than about 880 px.
                const float fullHeight = 430f, right = 136f, bottom = 92f;
                float canvasH = _parent != null && _parent.rect.height > 100f ? _parent.rect.height : 1080f;
                float fit = Mathf.Clamp((canvasH * 0.5f - 70f - bottom) / fullHeight, 0.5f, 0.7f);
                _card.localScale = new Vector3(fit, fit, 1f);
                _restPos = new Vector2(-right, bottom);
                _offset = new Vector2(40f, 0f);
                UIFactory.Place(_card, new Vector2(1f, 0f), _restPos, new Vector2(560f, fullHeight));
                UIFactory.Place(_frame, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(528f, 297f));
                UIFactory.Place(_caption.rectTransform, new Vector2(0f, 0f), new Vector2(20f, 12f), new Vector2(430f, 100f));
                UIFactory.Place(_stamp.rectTransform, new Vector2(1f, 0f), new Vector2(-18f, 84f), new Vector2(120f, 26f));
                _showSeconds = 5.5f;
                _restTilt = 1.4f;
            }
            else if (keeper)
            {
                // Larger print, bottom-centre, rising from below. It rests above the viewfinder's data row (which tops out at
                // 77 px) and is scaled down on short canvases so its top stays 70 px under the frame centre (the lower focus marks
                // reach about 40 px below it): 16:9 scale 0.86, 21:9 (943 high) 0.70, 4:3 and 16:10 about 0.93 to 1.
                const float rest = 100f, fullHeight = 430f;
                _restPos = new Vector2(0f, rest);
                float canvasH = _parent != null && _parent.rect.height > 100f ? _parent.rect.height : 1080f;
                float fit = Mathf.Clamp((canvasH * 0.5f - 70f - rest) / fullHeight, 0.6f, 1f);
                _card.localScale = new Vector3(fit, fit, 1f);
                _offset = new Vector2(0f, -70f);
                UIFactory.Place(_card, new Vector2(0.5f, 0f), _restPos, new Vector2(560f, fullHeight));
                UIFactory.Place(_frame, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(528f, 297f));
                UIFactory.Place(_caption.rectTransform, new Vector2(0f, 0f), new Vector2(20f, 12f), new Vector2(430f, 100f));
                UIFactory.Place(_stamp.rectTransform, new Vector2(1f, 0f), new Vector2(-18f, 84f), new Vector2(120f, 26f));
                _showSeconds = 5.5f;
                _restTilt = -2.2f;
            }
            else
            {
                _restPos = new Vector2(-UiStyle.Margin, UiStyle.Margin);
                _offset = new Vector2(60f, 0f);
                UIFactory.Place(_card, new Vector2(1f, 0f), _restPos, new Vector2(352f, 300f));
                UIFactory.Place(_frame, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(332f, 187f));
                UIFactory.Place(_caption.rectTransform, new Vector2(0f, 0f), new Vector2(14f, 10f), new Vector2(324f, 92f));
                _showSeconds = 3.8f;
                _restTilt = 1.4f;
            }
        }

        public void Update(float dt)
        {
            if (_age == float.MaxValue) return;
            _age += dt;
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_age / SlideSeconds));
            float fade = 1f - Mathf.Clamp01((_age - _showSeconds) / FadeSeconds);
            _group.alpha = slide * fade;
            _card.anchoredPosition = _restPos + _offset * (1f - slide);
            _card.localRotation = Quaternion.Euler(0f, 0f, _restTilt * (1f + 2f * (1f - slide))); // settles as it lands
            float develop = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_age - 0.1f) / DevelopSeconds));
            _developWash.color = new Color(1f, 1f, 1f, develop * 0.9f);
            if (_age > _showSeconds + FadeSeconds) { _age = float.MaxValue; _group.alpha = 0f; }
        }

        private static Color QualityColor(PhotoQuality q)
        {
            switch (q)
            {
                case PhotoQuality.Excellent: return new Color(0.72f, 0.5f, 0.08f);
                case PhotoQuality.Good: return new Color(0.24f, 0.46f, 0.2f);
                default: return new Color(0.45f, 0.42f, 0.38f);
            }
        }
    }
}
