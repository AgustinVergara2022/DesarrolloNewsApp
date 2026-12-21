
export interface CreateUpdateReadingListDto {
  name?: string;
  newsIds: number[];
}

export interface ReadingListDto {
  id: number;
  name?: string;
  ownerUserId?: string;
  newsIds: number[];
}
