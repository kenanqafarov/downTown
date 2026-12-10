using UnityEngine;

namespace DistopiaGames.Stillness
{
    public class KeyCollectible : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed = 90f;
        private bool _collected;

        private void Update()
        {
            if (!_collected)
            {
                transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (other.GetComponent<PlayerController>() != null)
            {
                _collected = true;
                gameObject.SetActive(false);
                GameManager.Instance?.CollectKey();
            }
        }
    }
}
