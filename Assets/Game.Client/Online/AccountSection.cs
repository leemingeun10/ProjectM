using Game.Client.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Client.Online
{
    // The "계정" part of the 설정 popup: who is signed in, and 계정 만들기 / 로그인 / 로그아웃.
    public sealed class AccountSection : MonoBehaviour
    {
        public const float Height = 300f;

        private TextMeshProUGUI status;
        private Button createButton;
        private Button signInButton;
        private Button signOutButton;
        private AccountFormPopup form;
        private Transform popupParent;

        public AccountFormPopup Form => form;
        public string StatusText => status != null ? status.text : "";

        public static AccountSection Create(RectTransform parent, Transform popupParent)
        {
            RectTransform root = UiKit.Rect(parent, "Account");
            root.sizeDelta = new Vector2(0f, Height);
            var section = root.gameObject.AddComponent<AccountSection>();
            section.popupParent = popupParent;
            section.Build(root);
            return section;
        }

        private void Build(RectTransform root)
        {
            TextMeshProUGUI title = UiKit.Label(root, "Title", "계정", 38, InkTheme.TextDark, UiFace.Title, TextAlignmentOptions.MidlineLeft);
            UiKit.Place(title.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(200f, 60f));
            title.rectTransform.pivot = new Vector2(0f, 1f);

            status = UiKit.Label(root, "Status", "", 30, InkTheme.TextDark, UiFace.Body, TextAlignmentOptions.TopLeft);
            status.textWrappingMode = TextWrappingModes.Normal;
            status.rectTransform.anchorMin = new Vector2(0f, 1f);
            status.rectTransform.anchorMax = new Vector2(1f, 1f);
            status.rectTransform.pivot = new Vector2(0f, 1f);
            status.rectTransform.anchoredPosition = new Vector2(0f, -64f);
            status.rectTransform.sizeDelta = new Vector2(0f, 90f);

            RectTransform row = UiKit.Rect(root, "Buttons");
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.sizeDelta = new Vector2(0f, UiKit.MinTouch);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            createButton = UiKit.Button(row, "CreateAccount", "계정 만들기", UiButtonKind.Secondary, () => OpenForm(true), 32f);
            signInButton = UiKit.Button(row, "SignIn", "로그인", UiButtonKind.Secondary, () => OpenForm(false), 32f);
            signOutButton = UiKit.Button(row, "SignOut", "로그아웃", UiButtonKind.Secondary, SignOut, 32f);
        }

        private void OnEnable()
        {
            OnlineService.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => OnlineService.Changed -= Refresh;

        public void Refresh()
        {
            if (status == null)
                return;
            bool online = OnlineService.IsOnline && OnlineService.Backend.IsSignedIn;
            string username = online ? OnlineService.Backend.Username : null;
            bool servicesUp = OnlineService.State != OnlineState.NotStarted && OnlineService.Backend.ActiveProfile != null;

            if (online && username != null)
                status.text = $"아이디 <b>{username}</b>로 연결되어 있습니다.\n<size=26>다른 기기에서도 이 아이디로 이어서 할 수 있습니다.</size>";
            else if (online)
                status.text = "게스트로 플레이 중입니다.\n<size=26>계정을 만들면 지금 진행을 다른 기기에서도 이어 갈 수 있습니다.</size>";
            else if (AccountService.SignedOut)
                status.text = "로그아웃했습니다.\n<size=26>로그인하거나, 게임을 다시 시작하면 새 게스트로 시작합니다.</size>";
            else
                status.text = "오프라인입니다.\n<size=26>계정 기능은 온라인일 때 쓸 수 있습니다.</size>";

            createButton.interactable = online && username == null;
            signInButton.interactable = servicesUp;
            signOutButton.interactable = online && username != null;
        }

        private void OpenForm(bool create)
        {
            if (form == null)
            {
                form = AccountFormPopup.Create(popupParent);
                form.Succeeded += OnSucceeded;
            }
            form.Open(create);
        }

        private void SignOut()
        {
            AccountService.SignOut();
            Refresh();
        }

        private void OnSucceeded(AccountResult result)
        {
            Refresh();
            // Another player's saves came onto the device: start the scene over so every screen
            // reads the merged saves (some keep what they read when first opened).
            if (result.DeviceChanged)
            {
                Debug.Log("[Account] 계정의 진행을 받아 와 화면을 다시 불러옵니다.");
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }
}
