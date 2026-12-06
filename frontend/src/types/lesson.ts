// ---------- learning content ----------
export interface LessonOutline {
  lesson_id: number;
  title: string;
  kind: "video" | "reading";
  position: number;
}
export interface ModuleT {
  module_id: number;
  title: string;
  position: number;
  lessons: LessonOutline[];
}
export interface Lesson {
  lesson_id: number;
  module_id: number;
  title: string;
  kind: "video" | "reading";
  video_url: string | null;
  body: string;
  resource_url: string | null;
  position: number;
}
