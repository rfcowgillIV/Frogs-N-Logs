using UnityEngine;
using System.Collections;

public class GameQuality : MonoBehaviour {

	[SerializeField]
	private GameObject water;
	[SerializeField]
	private GameObject dust;
	[SerializeField]
	private Terrain terrain;

	void Awake () {

		// If the quality level is less than 1...
		if (QualitySettings.GetQualityLevel () < 1) {

			// (Dec 2026: the water used to be switched off here too, which left the web version with
			// dry ponds. Today's cartoon water is cheap to draw, so it stays on everywhere.)

			// ...then disable the dust...
			dust.SetActive(false);

			// ...increase the pixel error on the heightmap.
			terrain.heightmapPixelError = 12;

		}
	}
}
