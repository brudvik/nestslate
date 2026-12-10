/** A message on the family's screens, newest first. */
export interface FamilyMessage {
  /** The message. */
  text: string;
  /** Who posted it, or nothing when they have left the family. */
  author?: string | null;
  /** When, UTC. */
  postedAtUtc: string;
}

/** The messages widget's data. */
export interface MessagesData {
  /** The newest messages. */
  messages: FamilyMessage[];
}
