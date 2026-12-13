
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource musicSource;

    [SerializeField] private AudioClip PuntosSonido;
    [SerializeField] private AudioClip FalloSonido;
    [SerializeField] private AudioClip CampanaSonido;
    [SerializeField] private AudioClip MusicaSonido;
    [SerializeField] private float musicDuration = 70f;

    public void PlayPuntos()
    {
        sfxSource.PlayOneShot(PuntosSonido);
    }

    public void PlayFallo()
    {
        sfxSource.PlayOneShot(FalloSonido);
    }

    public void PlayCampana()
    {
        sfxSource.PlayOneShot(CampanaSonido);
    }

    public void StartMusic()
    {
        musicSource.clip = MusicaSonido;
        musicSource.loop = true;
        musicSource.Play();

        CancelInvoke(nameof(StopMusic));
        Invoke(nameof(StopMusic), musicDuration);
    }

    public void StopMusic()
    {
        CancelInvoke(nameof(StopMusic));
        musicSource.Stop();
    }
}
