// ── Import only what actually exists in livekit-client v2.x ──
import {
    Room,
    RoomEvent,
    Track
} from 'https://cdn.jsdelivr.net/npm/livekit-client@2.5.4/dist/livekit-client.esm.mjs';

let room = null;

export async function connectToRoom(host, token, localVideoId, remoteVideoId) {
    try {
        // RoomOptions is NOT a named export — pass options object directly
        room = new Room({
            adaptiveStream: true,
            dynacast: true,
        });

        // ── Remote tracks ─────────────────────────────────
        room.on(RoomEvent.TrackSubscribed, (track, publication, participant) => {
            if (track.kind === Track.Kind.Video) {
                const el = document.getElementById(remoteVideoId);
                if (el) track.attach(el);
            }
            if (track.kind === Track.Kind.Audio) {
                track.attach();
            }
        });

        room.on(RoomEvent.TrackUnsubscribed, (track) => {
            track.detach();
        });

        // ── Connect ───────────────────────────────────────
        await room.connect(host, token);
        console.log('LiveKit connected to room:', room.name);

        // ── Enable local camera + mic ─────────────────────
        await room.localParticipant.enableCameraAndMicrophone();

        // ── Attach local video ────────────────────────────
        const localEl = document.getElementById(localVideoId);
        if (localEl) {
            // v2.x API: getTrackPublication(source)
            const cameraPub = room.localParticipant
                .getTrackPublication(Track.Source.Camera);

            if (cameraPub && cameraPub.track) {
                cameraPub.track.attach(localEl);
            } else {
                // Fallback: wait for local track to publish
                room.localParticipant.on(
                    'localTrackPublished',
                    (pub) => {
                        if (pub.kind === Track.Kind.Video && localEl) {
                            pub.track?.attach(localEl);
                        }
                    }
                );
            }
        }

    } catch (err) {
        console.error('LiveKit connectToRoom error:', err);
        throw err;
    }
}

export async function disconnectFromRoom() {
    if (room) {
        try { await room.disconnect(); } catch { }
        room = null;
    }
}

export async function toggleMic(muted) {
    if (!room) return;
    try {
        await room.localParticipant.setMicrophoneEnabled(!muted);
    } catch (err) {
        console.error('toggleMic error:', err);
    }
}

export async function toggleCamera(hidden) {
    if (!room) return;
    try {
        await room.localParticipant.setCameraEnabled(!hidden);
    } catch (err) {
        console.error('toggleCamera error:', err);
    }
}