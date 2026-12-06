/** Turns a YouTube / Vimeo / direct-file URL into a player. Anything else becomes a link. */
export function VideoPlayer({ url }: { url: string }) {
  const yt = url.match(/(?:youtube\.com\/watch\?v=|youtu\.be\/|youtube\.com\/embed\/)([\w-]{6,})/);
  const vimeo = url.match(/vimeo\.com\/(?:video\/)?(\d+)/);
  if (yt) {
    return (
      <div className="video">
        <iframe src={`https://www.youtube-nocookie.com/embed/${yt[1]}`} title="Lesson video" allowFullScreen />
      </div>
    );
  }
  if (vimeo) {
    return (
      <div className="video">
        <iframe src={`https://player.vimeo.com/video/${vimeo[1]}`} title="Lesson video" allowFullScreen />
      </div>
    );
  }
  if (/\.(mp4|webm|ogg)(\?.*)?$/i.test(url)) {
    return (
      <div className="video">
        <video src={url} controls />
      </div>
    );
  }
  return (
    <p>
      <a href={url} target="_blank" rel="noreferrer">Open the video in a new tab</a>
    </p>
  );
}
