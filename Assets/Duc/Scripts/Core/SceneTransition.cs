using System.Collections;
using System.Collections.Generic;
using TrainSort.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Duc
{
    public class SceneTransition : MonoBehaviour
    {
        public Animator transitionAnim;

        private void Start()
        {
            if (transitionAnim != null)
            {
                transitionAnim.Play("Start_Transition", 0, 0f);
            }
        }

        public void LoadSceneAnim()
        {
            if (transitionAnim != null)
            {
                transitionAnim.SetTrigger("end");
            }

            AudioManager.Instance.PlaySFX("mission_popup");
        }

        public void LoadScene(int index)
        {
            StartCoroutine(DelayLoadScene(index));
        }

        private IEnumerator DelayLoadScene(int index)
        {
            LoadSceneAnim();      
            yield return new WaitForSeconds(1.6f);
            SceneManager.LoadScene(index);
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}

