using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
using System.IO;
#endif

[RequireComponent(typeof(Image))]
public class OccasionalCycleGifImage : MonoBehaviour
{
    [Header("Sprite Folder")]
    [SerializeField] UnityEngine.Object _spriteFolder;
    [SerializeField] Sprite[] _pics;

    [Header("Animation Timing")]
    [SerializeField] float _minDelay = 5f;
    [SerializeField] float _maxDelay = 15f;
    [SerializeField] float _imageDelay = 0.1f;

    Image _image;

    void Awake()
    {
        _image = GetComponent<Image>();
    }

    void OnEnable()
    {
        if (_image == null)
            _image = GetComponent<Image>();

        if (_pics == null || _pics.Length == 0)
            return;

        _image.sprite = _pics[0];
        StartCoroutine(PlayAnimation());
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (_spriteFolder == null)
            return;

        string folderPath = AssetDatabase.GetAssetPath(_spriteFolder);

        if (!AssetDatabase.IsValidFolder(folderPath))
            return;

        string[] guids = AssetDatabase.FindAssets("", new[] { folderPath });
        List<string> pngPaths = new List<string>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetExtension(path).ToLowerInvariant() == ".png")
                pngPaths.Add(path);
        }

        pngPaths.Sort();

        List<Sprite> sprites = new List<Sprite>();

        foreach (string path in pngPaths)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);

            foreach (UnityEngine.Object asset in assets)
            {
                if (asset is Sprite sprite)
                    sprites.Add(sprite);
            }
        }

        _pics = sprites.ToArray();
        EditorUtility.SetDirty(this);
    }
#endif

    IEnumerator PlayAnimation()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                UnityEngine.Random.Range(
                    Mathf.Max(0f, _minDelay),
                    Mathf.Max(_minDelay, _maxDelay)));

            for (int i = 1; i < _pics.Length; i++)
            {
                _image.sprite = _pics[i];
                yield return new WaitForSeconds(Mathf.Max(0f, _imageDelay));
            }

            _image.sprite = _pics[0];
        }
    }
}
