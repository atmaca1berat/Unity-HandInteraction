using UnityEngine;
using System.Collections.Generic;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Mediapipe.Unity.Sample.HandLandmarkDetection;

public class HandInteractor : MonoBehaviour
{
    [System.Serializable]
    public struct InteractionPair
    {
        public GameObject targetObject;
        public GameObject spawnPrefab;
        public AudioClip animalSound;
        public Vector3 spawnRotation;
    }

    [Header("Connections")]
    public HandLandmarkerRunner handLandmarkerRunner;
    public Camera mainCamera;
    public List<InteractionPair> interactionPairs;
    public RectTransform debugCursor;

    [Header("Settings")]
    public float cooldownTime = 0.5f;
    public float lerpSpeed = 10f;

    private float nextFireTime = 0f;
    private AudioSource audioSource;
    private GameObject draggedObject;
    private float initialZDistance;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    void Update()
    {
        if (handLandmarkerRunner == null) return;

        var taskResult = handLandmarkerRunner.result;

        if (taskResult.handLandmarks != null && taskResult.handLandmarks.Count > 0)
        {
            var landmarks = taskResult.handLandmarks[0].landmarks;

            if (landmarks.Count > 8)
            {
                var indexTip = landmarks[8];
                ProcessFingerTip(indexTip.x, indexTip.y);
            }
        }
        else
        {
            draggedObject = null;
        }
    }

    void ProcessFingerTip(float x, float y)
    {
        Vector3 screenPoint = new Vector3(
            x * UnityEngine.Screen.width,
            (1 - y) * UnityEngine.Screen.height,
            0
        );

        if (debugCursor != null)
        {
            debugCursor.position = screenPoint;
        }

        Ray ray = mainCamera.ScreenPointToRay(screenPoint);

        if (draggedObject != null)
        {
            Vector3 targetPosition = ray.GetPoint(initialZDistance);
            draggedObject.transform.position = Vector3.Lerp(draggedObject.transform.position, targetPosition, Time.deltaTime * lerpSpeed);
            return;
        }

        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            if (Time.time >= nextFireTime && IsInitialTarget(hit.collider.gameObject))
            {
                CheckInteraction(hit.collider.gameObject);
            }
            else if (hit.collider.GetComponent<Rigidbody>() != null)
            {
                draggedObject = hit.collider.gameObject;
                initialZDistance = Vector3.Distance(mainCamera.transform.position, draggedObject.transform.position);
            }
        }
    }

    bool IsInitialTarget(GameObject obj)
    {
        foreach (var pair in interactionPairs)
        {
            if (pair.targetObject == obj) return true;
        }
        return false;
    }

    void CheckInteraction(GameObject hitObject)
    {
        foreach (var pair in interactionPairs)
        {
            if (pair.targetObject == hitObject)
            {
                SpawnObject(pair.spawnPrefab, hitObject.transform.position, pair.spawnRotation);
                PlaySound(pair.animalSound);
                Destroy(hitObject);
                nextFireTime = Time.time + cooldownTime;
                break;
            }
        }
    }

    void SpawnObject(GameObject prefab, Vector3 position, Vector3 rotationOffset)
    {
        if (prefab != null)
        {
            Quaternion prefabRotation = prefab.transform.rotation;
            Quaternion finalRotation = prefabRotation * Quaternion.Euler(rotationOffset);
            GameObject spawned = Instantiate(prefab, position, finalRotation);

            if (spawned.GetComponent<Rigidbody>() == null)
            {
                Rigidbody rb = spawned.AddComponent<Rigidbody>();
                rb.useGravity = false;
                rb.isKinematic = true;
            }
        }
    }

    void PlaySound(AudioClip clipToPlay)
    {
        if (audioSource != null && clipToPlay != null)
        {
            audioSource.PlayOneShot(clipToPlay);
        }
    }
}