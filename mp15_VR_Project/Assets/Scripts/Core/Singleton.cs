using UnityEngine;

/// <summary>
/// 씬에 하나만 있어야 하는 컴포넌트가 상속해서 쓰는 싱글톤. 자식의 Awake에서 SetSingleton()을 먼저 부른다.
/// </summary>
public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    private static T _instance;

    public static T Instance
    {
        get
        {
            // 다른 스크립트가 이 오브젝트의 Awake보다 먼저 부를 수 있어서, 비어 있으면 씬에서 찾아 둠
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<T>();
            }

            return _instance;
        }
    }

    /// <summary>
    /// 이 오브젝트를 Instance로 등록한다. 이미 다른 오브젝트가 등록돼 있으면 자신을 지우고 false를 돌려준다.
    /// </summary>
    protected bool SetSingleton()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning($"Singleton : 씬에 {typeof(T).Name}이(가) 둘 이상이라 하나를 지웁니다");
            Destroy(gameObject);
            return false;
        }

        _instance = this as T;
        return true;
    }
}
