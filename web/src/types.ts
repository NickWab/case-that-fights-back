export type Stage = 'held' | 'denial' | 'partialAdmission' | 'truth';
export type Mood = 'composed' | 'defensive' | 'shaken' | 'exposed';
export type Kind = 'watch' | 'key' | 'photoPlate' | 'receipt' | 'starPlate' | 'burnedPage' | 'prints' | 'weight' | 'scoreSheet' | 'letter'
  | 'glass' | 'button' | 'glove' | 'candle' | 'ledger' | 'ticket' | 'photograph' | 'bottle' | 'handkerchief' | 'boots' | 'tool' | 'jewel';
export type SceneryKind = 'observatory' | 'manor' | 'island' | 'ship' | 'theatre' | 'hotel' | 'abbey';
export type Standing = 'claimed' | 'proven' | 'disproven';

export interface CaseSummary {
  id: string; title: string; place: string; updatedAt: string; closed: boolean;
  evidenceFound: number; evidenceTotal: number; questions: number;
}
export interface Cover { id: string; title: string; note: string }
export interface Making {
  available: boolean; low: number; high: number; limit: number; state: 'idle' | 'working' | 'ready' | 'failed';
  step?: 'truth' | 'knowledge' | 'lies' | 'evidence' | 'review'; startedAt?: string; spent: number; caseId?: string; problem?: string;
}
export interface Look {
  face: 'oval' | 'square' | 'long' | 'round'; skin: number;
  hair: 'cropped' | 'sidePart' | 'receding' | 'bun' | 'waves' | 'bob';
  hairColour: 'black' | 'brown' | 'auburn' | 'grey' | 'white';
  outfit: 'workShirt' | 'highCollar' | 'turtleneck' | 'suitAndTie' | 'shawl';
  glasses: boolean; facialHair: 'none' | 'moustache' | 'beard'; lined: boolean;
}
export interface Voice { kind: 'deep' | 'light'; pitch: number; pace: number }
export interface Plan { x: number; y: number; width: number; height: number }
export interface Spot { id: string; name: string; searched: boolean; result?: string }
export interface Room { id: string; name: string; description: string; plan: Plan; locked?: string; spots: Spot[] }
export interface Turn {
  id: string; kind: 'ask' | 'present' | 'press'; text?: string; evidenceId?: string; claimId?: string;
  moved?: Stage; found: string[]; reply?: string;
}
export interface Crack { claimId: string; claim: string; stage: Stage; note: string; canPress: boolean; needsMoreProof: boolean }
export interface Suspect {
  id: string; name: string; age: number; occupation: string; publicFacts: string; look: Look; voice: Voice; statement: string;
  mood: Mood; status: string; cracks: Crack[]; turns: Turn[];
}
export interface Evidence {
  id: string; name: string; kind: Kind; description: string; where: string; details: { label: string; text?: string }[];
}
export interface TimelineEntry { from: string; to: string; text: string; standing: Standing; suspectId?: string; source: string }
export interface BoardCard { id: string; x: number; y: number; text?: string }
export interface BoardString { a: string; b: string }
export interface Board { revision: number; cards: BoardCard[]; strings: BoardString[] }
export interface View {
  id: string; version: number; title: string; place: string; placeDescription: string; scenery?: SceneryKind; closed: boolean;
  victim: { name: string; age: number; occupation: string; description: string };
  openingFacts: string[]; rooms: Room[]; passages: { a: string; b: string }[]; suspects: Suspect[];
  evidence: Evidence[]; evidenceTotal: number; timeline: TimelineEntry[]; board: Board; questions: number;
}
export interface ActionResult { text?: string; found: string[]; openedRooms: string[] }
export interface Option { id: string; text: string }
export interface Choices { motives: Option[]; methods: Option[]; maxEvidence: number }
export interface Accusation { suspectId: string; motiveId: string; methodId: string; evidenceIds: string[] }
export interface Explained { name: string; kind: Kind; text: string; found: boolean; used: boolean }
export interface Reveal {
  solved: boolean; score: number; lines: { label: string; points: number; outOf: number }[];
  accusedId: string; killerId: string; motive: string; method: string; summary: string;
  starts: string; ends: string; murderAt: string; murderRoomId: string;
  people: { id: string; name: string }[];
  movements: { personId: string; roomId: string; from: string; to: string }[];
  moments: { at: string; roomId: string; people: string[]; text: string }[];
  lies: { suspectId: string; claim: string; truth: string; reason: string; broken: boolean }[];
  clues: Explained[]; redHerrings: Explained[];
}
